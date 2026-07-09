using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>
/// Service de lecture du Knowledge Centre (US-081) — parcours cloisonné pour la réutilisation.
///
/// Deux filtres cumulatifs sont appliqués CÔTÉ SERVEUR (jamais post-filtrage client) :
///   - R-SRC-02 : cloisonnement par droits de l'Access Profile courant (Department + Confidentiality Level),
///     refus par défaut (port BC-08 <see cref="IKnowledgeAccessPolicy"/>). Une entrée hors périmètre n'existe
///     pas dans la vue (aucune fuite d'existence).
///   - R-REP-02 : une entrée de catégorie Mission Report N'APPARAÎT que si le report sous-jacent est
///     <c>Published</c> (vérifié en direct via le référentiel BC-06). Un report Unpublished n'existe pas dans
///     le read model exposé.
///
/// La consultation d'une entrée précise (<see cref="Consult"/>) est journalisée (BC-10). Un accès direct par
/// identifiant à une entrée non habilitée est refusé (NEUTRE) et journalisé (abuse case US-081).
/// </summary>
public sealed class KnowledgeCentreReader
{
    private readonly IKnowledgeCentreCatalog _catalog;
    private readonly IMissionReportStore _reports;
    private readonly IKnowledgeAccessPolicy _access;
    private readonly IKnowledgeAuditSink _audit;
    private readonly IClock _clock;

    public KnowledgeCentreReader(
        IKnowledgeCentreCatalog catalog, IMissionReportStore reports, IKnowledgeAccessPolicy access,
        IKnowledgeAuditSink audit, IClock clock)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _reports = reports ?? throw new ArgumentNullException(nameof(reports));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Parcours nominal (US-081) sans pagination explicite — délègue au parcours borné (défaut).</summary>
    public KnowledgeResult<KnowledgeCentreView> Browse(AccessProfile actor) =>
        Browse(actor, KnowledgeCentreBrowseQuery.Default);

    /// <summary>
    /// Parcours BORNÉ (US-081 — Back l.37 / SEC l.31 / NFR l.27) : entrées habilitées regroupées par
    /// catégorie, après filtre de facette optionnelle et pagination CÔTÉ SERVEUR. Les paramètres sont
    /// bornés (<see cref="KnowledgeCentreBrowseQuery.Normalized"/>) avant tout accès aux données : un
    /// client ne peut pas contourner ces bornes. État Vide = aucune impasse côté UI.
    /// </summary>
    public KnowledgeResult<KnowledgeCentreView> Browse(AccessProfile actor, KnowledgeCentreBrowseQuery query)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(query);
        var q = query.Normalized();

        IReadOnlyList<KnowledgeCentreEntry> all;
        try { all = _catalog.All(); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<KnowledgeCentreView>.Unavailable(); }

        // Filtre de droits (R-SRC-02 / R-REP-02) PUIS facette catégorie optionnelle. Ordre global déterministe
        // (par catégorie, ordre du catalogue préservé) pour une pagination stable.
        var working = all
            .Where(e => IsVisible(actor, e))
            .Where(e => q.Category is null || e.Category == q.Category)
            .OrderBy(e => (int)e.Category)
            .ToList();

        var total = working.Count;
        var paged = working.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList();
        var hasMore = q.Page * q.PageSize < total;

        var byCategory = paged
            .GroupBy(e => e.Category)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<KnowledgeCentreEntryView>)g.Select(ToView).ToList());

        return KnowledgeResult<KnowledgeCentreView>.Ok(
            new KnowledgeCentreView(byCategory, total, q.Page, q.PageSize, hasMore));
    }

    /// <summary>Consultation d'une entrée précise (US-081). Journalisée si autorisée ; refus NEUTRE + journalisé sinon (accès direct non habilité).</summary>
    public KnowledgeResult<KnowledgeCentreEntryView> Consult(AccessProfile actor, string entryId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        EntryId id;
        try { id = EntryId.Of(entryId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<KnowledgeCentreEntryView>.Invalid(ex.Field, ex.Message); }

        bool found;
        KnowledgeCentreEntry entry;
        try { found = _catalog.TryGet(id, out entry); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<KnowledgeCentreEntryView>.Unavailable(); }

        // Non trouvé OU non habilité OU report non publié → refus NEUTRE indistinguable (R-SRC-02, R-REP-02).
        if (!found || !IsVisible(actor, entry))
        {
            Deny(actor, id.Value, "KnowledgeEntryAccessAttempt", "SecurityEvent:UnauthorizedEntryAccess");
            return KnowledgeResult<KnowledgeCentreEntryView>.NotFound();
        }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, "KnowledgeEntryConsulted", entry.Id.Value, "Recorded", $"category={entry.Category}"));
        // Consult porte le CONTENU texte de l'entrée (E5) — habilitation déjà vérifiée ci-dessus. Inerte (échappé au sink).
        return KnowledgeResult<KnowledgeCentreEntryView>.Ok(ToDetailView(entry));
    }

    /// <summary>
    /// CONTENU texte d'une entrée précise (E5, T-E5-KNOWLEDGE-CONTENT-READ). Sert l'endpoint gardé <c>/content</c>
    /// consommé par le visualiseur E4 (front). RÉUTILISE EXACTEMENT la garde d'accès de <see cref="Consult"/>
    /// (cloisonnement R-SRC-02 + confidentialité + Published R-REP-02 pour un Mission Report) : hors périmètre →
    /// refus NEUTRE indistinguable (404), aucune fuite d'existence. Autorisée + journalisée sinon. Le corps est
    /// transporté INERTE (neutralisé au stockage, échappé au sink de sortie — ADR-013) ; <c>null</c> ⇒ chaîne vide.
    /// </summary>
    public KnowledgeResult<string> ConsultContent(AccessProfile actor, string entryId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        EntryId id;
        try { id = EntryId.Of(entryId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<string>.Invalid(ex.Field, ex.Message); }

        bool found;
        KnowledgeCentreEntry entry;
        try { found = _catalog.TryGet(id, out entry); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<string>.Unavailable(); }

        // MÊME garde que Consult : non trouvé OU non habilité OU report non publié → refus NEUTRE (R-SRC-02/R-REP-02).
        if (!found || !IsVisible(actor, entry))
        {
            Deny(actor, id.Value, "KnowledgeEntryContentAccessAttempt", "SecurityEvent:UnauthorizedEntryAccess");
            return KnowledgeResult<string>.NotFound();
        }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, "KnowledgeEntryContentRead", entry.Id.Value, "Recorded", $"category={entry.Category}"));
        return KnowledgeResult<string>.Ok(entry.Body ?? string.Empty);
    }

    /// <summary>
    /// Une entrée est visible pour le profil si (1) l'Access Profile est habilité au cloisonnement de l'entrée
    /// (R-SRC-02) ET (2) pour un Mission Report, le report sous-jacent est Published (R-REP-02).
    /// </summary>
    internal bool IsVisible(AccessProfile actor, KnowledgeCentreEntry entry)
    {
        if (!_access.CanAccess(actor, entry.Department, entry.Confidentiality))
            return false;

        if (entry.Category == KnowledgeCategory.MissionReport)
        {
            // R-REP-02 : visible seulement si le report existe ET est Published.
            if (entry.SourceReport is null || !_reports.TryGet(entry.SourceReport, out var report))
                return false;
            if (report.PublicationStatus != PublicationStatus.Published)
                return false;
        }
        return true;
    }

    /// <summary>Projection LÉGÈRE (parcours Browse) : métadonnées seules, sans corps (le contenu passe par l'endpoint gardé).</summary>
    internal static KnowledgeCentreEntryView ToView(KnowledgeCentreEntry e) =>
        new(e.Id.Value, e.Category, e.Title, e.Confidentiality, e.Department?.Code, e.ReuseCount);

    /// <summary>Projection DÉTAILLÉE (Consult d'une entrée habilitée) : porte aussi le corps texte (E5).</summary>
    internal static KnowledgeCentreEntryView ToDetailView(KnowledgeCentreEntry e) =>
        new(e.Id.Value, e.Category, e.Title, e.Confidentiality, e.Department?.Code, e.ReuseCount, e.Body);

    private void Deny(AccessProfile actor, string? target, string evt, string detail) =>
        _audit.Record(new KnowledgeAuditEntry(_clock.UtcNow, actor.ProfileId, evt, target, "Denied", detail));
}

using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>
/// Section de l'aperçu structuré (US-045 / ADR-030) : le contenu TEXTE d'une Contribution retenue, dans
/// l'ordre d'assemblage (US-041), avec son en-tête (Direction source + libellé). Le texte est INERTE ;
/// il est échappé AU SINK au rendu (ADR-013). Aucun HTML actif n'est transporté.
/// </summary>
public sealed record PreviewSection(int Order, string DepartmentCode, string? DeliverableLabel, string Text);

/// <summary>
/// Source composant la version (US-045) : identité + libellé d'une Contribution/document. Sert la « liste
/// des sources » de l'aperçu ; ne transporte aucun contenu.
/// </summary>
public sealed record PreviewSource(string ContributionId, string DepartmentCode, string? DeliverableLabel);

/// <summary>
/// Read model d'aperçu STRUCTURÉ d'une version consolidée (US-045 / ADR-030 §Contrat 5.2). Rendu LISIBLE
/// in-app : sections de contenu texte (ordre d'assemblage), liste des sources, marqueur « version faisant
/// foi ». Calculé CÔTÉ SERVEUR (le client ne recompute jamais l'autorité — SEC-REQ-22). Aucun contenu
/// binaire n'est récupéré ni envoyé à un service externe (résidence des données G0 q8 / R-SRC-01).
/// </summary>
public sealed record StructuredPreview(
    string FinalDocId,
    string VersionId,
    int Ordinal,
    // Marqueur « version faisant foi » : n'est vrai que sur la version faisant foi ET signée (R-FIN-01),
    // jamais sur une version supersédée ni sur une version figée en attente d'approbation.
    bool IsSourceOfTruth,
    // Sections dans l'ordre d'assemblage, texte NEUTRALISÉ au sink (front).
    IReadOnlyList<PreviewSection> Sections,
    // Liste des sources composant la version.
    IReadOnlyList<PreviewSource> Sources,
    string ConfidentialityCode);

/// <summary>
/// Adaptateur par défaut du <see cref="IContributionTextProvider"/> quand le host n'en fournit pas : lit le
/// texte via le <see cref="IContributionCatalog"/> (Contributions retenables). Suffisant en test et pour une
/// version dont les sources restent sélectionnables ; le host branche un adaptateur plus robuste (lecture par
/// identité indépendante de la sélectabilité) pour l'aperçu d'une version figée.
/// </summary>
public sealed class CatalogContributionTextProvider : IContributionTextProvider
{
    private readonly IContributionCatalog _catalog;

    public CatalogContributionTextProvider(IContributionCatalog catalog) =>
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    public bool TryGet(ContributionRef id, out ContributionContent content)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (_catalog.TryGet(id, out var descriptor))
        {
            content = new ContributionContent(descriptor.ContentRef, descriptor.DepartmentCode, descriptor.DeliverableLabel);
            return true;
        }
        content = null!;
        return false;
    }
}

/// <summary>
/// Service applicatif US-045 (ADR-030) : produit l'aperçu STRUCTURÉ d'une version consolidée = sections de
/// contenu texte (ordre d'assemblage US-041), liste des sources (<c>DocumentVersion.SourceContributions</c>),
/// marqueur « version faisant foi » (R-FIN-01, calcul serveur).
///
/// Sécurité : garde d'accès SERVEUR (capacité <c>ReadDocument</c> + habilitation mission + cloisonnement
/// C2/C3, réutilise <see cref="DocumentReadPolicy"/> + <see cref="IMissionAuthorization"/> comme la
/// consultation US-061). Refus NEUTRE (<see cref="FailureKind.NotFound"/>) sans révéler l'existence
/// (non-divulgation) ; la tentative est journalisée. Le texte des sections est le contenu inline déjà
/// neutralisé côté BC-03 — AUCUN appel binaire externe (le seam M365 reste post-MVP). La neutralisation
/// anti-injection reste appliquée AU SINK au rendu (ADR-013) ; ce read model ne transporte que du texte inerte.
/// </summary>
public sealed class StructuredPreviewReader
{
    private readonly IFinalDocumentStore _store;
    private readonly DocumentReadPolicy _readPolicy;
    private readonly IMissionAuthorization _missionAuth;
    private readonly IContributionTextProvider _text;
    private readonly IDocumentsAuditSink _audit;
    private readonly IClock _clock;

    public StructuredPreviewReader(
        IFinalDocumentStore store, DocumentReadPolicy readPolicy, IMissionAuthorization missionAuth,
        IContributionTextProvider text, IDocumentsAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _readPolicy = readPolicy ?? throw new ArgumentNullException(nameof(readPolicy));
        _missionAuth = missionAuth ?? throw new ArgumentNullException(nameof(missionAuth));
        _text = text ?? throw new ArgumentNullException(nameof(text));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Aperçu structuré d'une version précise (US-045). La version demandée est reflétée telle quelle (figée
    /// si soumise, US-044). Aucune section (version sans contenu consolidé, ex. upload) → Ok avec 0 section →
    /// état Vide côté front. Hors portée / non habilité → refus NEUTRE (NotFound) + journalisation.
    /// </summary>
    public DocumentResult<StructuredPreview> GetPreview(
        AccessProfile actor, string missionId, string finalDocId, string versionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionRef mission; FinalDocId docId; DocumentVersionId verId;
        try
        {
            mission = MissionRef.Of(missionId);
            docId = FinalDocId.Of(finalDocId);
            verId = DocumentVersionId.Of(versionId);
        }
        catch (DocumentsValidationException ex) { return DocumentResult<StructuredPreview>.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try { if (!_store.TryGet(docId, out document)) return DocumentResult<StructuredPreview>.NotFound(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<StructuredPreview>.Unavailable(); }

        // Cohérence de route : le document doit appartenir à la mission demandée. Un décalage renvoie le MÊME
        // refus neutre qu'une ressource absente (aucun oracle d'existence — non-divulgation, AB-01).
        if (document.Mission != mission)
            return DocumentResult<StructuredPreview>.NotFound();

        // Garde de lecture SERVEUR (capacité ReadDocument + habilitation mission + C3). Refus NEUTRE sans
        // révéler l'existence ; la tentative hors portée est journalisée (abuse : lien direct vers une version).
        if (!Authorized(actor, document))
        {
            AuditDenied(actor, document);
            return DocumentResult<StructuredPreview>.NotFound();
        }

        var version = document.Versions.SingleOrDefault(v => v.Id == verId);
        if (version is null)
            return DocumentResult<StructuredPreview>.NotFound();

        // Sections dans l'ordre d'assemblage (US-041). Le texte vient du contenu inline neutralisé BC-03 ;
        // une source dont le texte n'est plus récupérable est listée mais sa section reste vide (jamais un
        // contenu binaire ni un appel externe — G0 q8).
        var sections = new List<PreviewSection>();
        var sources = new List<PreviewSource>();
        var order = 0;
        foreach (var sourceRef in version.SourceContributions)
        {
            order++;
            if (_text.TryGet(sourceRef, out var content))
            {
                sections.Add(new PreviewSection(order, content.DepartmentCode, content.DeliverableLabel, content.Text));
                sources.Add(new PreviewSource(sourceRef.Value, content.DepartmentCode, content.DeliverableLabel));
            }
            else
            {
                sections.Add(new PreviewSection(order, string.Empty, null, string.Empty));
                sources.Add(new PreviewSource(sourceRef.Value, string.Empty, null));
            }
        }

        // Marqueur « version faisant foi » = version courante ET signée (R-FIN-01, calcul serveur SEC-REQ-22) :
        // jamais sur une version supersédée, ni sur une version figée en attente d'approbation.
        var isSourceOfTruth = SourceOfTruthBadge.For(version) == SourceOfTruthBadgeState.SourceOfTruth;

        // Journalisation de l'accès à l'aperçu (qui/quand/version) — jamais le contenu lui-même (US-045 §Sécurité).
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "PreviewOpened", document.Mission.Value, document.Id.Value,
            version.Id.Value, "Recorded", $"v{version.Ordinal};Sections={sections.Count}"));

        return DocumentResult<StructuredPreview>.Ok(new StructuredPreview(
            document.Id.Value, version.Id.Value, version.Ordinal, isSourceOfTruth, sections, sources,
            version.Classification.ToString()));
    }

    private bool Authorized(AccessProfile actor, FinalDocument document) =>
        _missionAuth.IsAuthorizedOnMission(actor, document.Mission)
        && _readPolicy.CanRead(actor, document.Classification, document.OwnerDepartment);

    private void AuditDenied(AccessProfile actor, FinalDocument document) =>
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "PreviewOpened", document.Mission.Value, document.Id.Value, null,
            "Denied", "SecurityEvent:Unauthorized"));
}

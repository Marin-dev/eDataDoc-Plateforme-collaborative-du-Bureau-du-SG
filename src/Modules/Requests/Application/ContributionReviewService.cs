using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// PORTE DE RÉVISION #1 (US-039) — le DataDoc (P03) relit chaque contribution reçue avant l'assemblage et
/// la VALIDE (elle devient sélectionnable, R-CON-03) ou la RENVOIE avec commentaire (branche US-034,
/// <c>Submitted → Pending</c>, portée par <see cref="DraftLifecycleService.ReturnForRevision"/>). Ce service
/// porte : (1) la LECTURE de la file « contributions à réviser » d'une mission, (2) la commande VALIDER.
///
/// Sécurité (SEC-REQ) : autorisation SERVEUR réelle (seul P03 décide/consulte — 403 sinon ; P04/P05 refusés),
/// cloisonnement Department INCHANGÉ (refus NEUTRE hors périmètre — non-divulgation, AB-01), décision tracée
/// en append-only (qui/quand/verdict). La validation ne change PAS le niveau de classification (invariant).
/// Aucune logique n'est réécrite : la sélectabilité passe par <see cref="Contribution.ValidateForAssembly"/>.
/// </summary>
public sealed class ContributionReviewService
{
    /// <summary>Longueur de l'aperçu texte projeté au DataDoc (métadonnée d'affichage, contenu inerte).</summary>
    private const int PreviewLength = 280;

    private readonly IInputRequestStore _requests;
    private readonly IContributionStore _contributions;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;
    // ADR-039 : content store des octets — permet de renseigner IsPreviewable/PreviewContentUri de l'aperçu
    // mission-scoped (US-094) de façon COHÉRENTE avec le lecteur de contenu ADR-039. Défaut FAIL-CLOSED.
    private readonly IAttachmentContentStore _contentStore;

    public ContributionReviewService(
        IInputRequestStore requests, IContributionStore contributions, IRequestsAuditSink audit, IClock clock,
        IAttachmentContentStore? contentStore = null)
    {
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        _contributions = contributions ?? throw new ArgumentNullException(nameof(contributions));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _contentStore = contentStore ?? NullAttachmentContentStore.Instance;
    }

    // --- US-039 : LISTER les contributions reçues à réviser pour une mission (DataDoc P03). ---------------

    /// <summary>
    /// File de révision d'une mission : pour chaque Draft <see cref="DraftStatus.Submitted"/> du périmètre
    /// autorisé, la contribution ACTIVE (la plus récente) avec son verdict (PendingReview / Validated). État
    /// Vide = liste vide (aucune contribution à réviser) ; état Erreur = <see cref="FailureKind.Unavailable"/>.
    /// </summary>
    public RequestResult<IReadOnlyList<ContributionReviewItem>> ListForReview(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!RequestsCommandPolicy.CanReviewContributions(actor.Role))
        {
            AuditDenied(actor, null, null, "ReviewContributions");
            return RequestResult<IReadOnlyList<ContributionReviewItem>>.Forbidden();
        }

        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (RequestsValidationException ex) { return RequestResult<IReadOnlyList<ContributionReviewItem>>.Invalid(ex.Field, ex.Message); }

        IReadOnlyList<InputRequest> all;
        try { all = _requests.All(); }
        catch (RequestsStoreUnavailableException) { return RequestResult<IReadOnlyList<ContributionReviewItem>>.Unavailable(); }

        var items = new List<ContributionReviewItem>();
        foreach (var request in all)
        {
            if (request.Mission is null || request.Mission.Value != mission.Value)
                continue;

            foreach (var draft in request.Drafts)
            {
                if (draft.Status != DraftStatus.Submitted)
                    continue;

                // Cloisonnement Department (R-INP-06) : le décideur ne voit que les Drafts de son périmètre.
                if (!RequestsCloisonnement.CoversDepartment(actor, draft.Department))
                    continue;

                var active = LatestContribution(draft.Id);
                if (active is null)
                    continue; // Draft Submitted sans contribution matérialisée (état incohérent) : ignoré.

                items.Add(new ContributionReviewItem(
                    RequestId: request.Id.Value,
                    DraftId: draft.Id.Value,
                    ContributionId: active.Id.Value,
                    DepartmentCode: draft.Department.Code,
                    Deliverable: draft.Deliverable,
                    Title: request.Title,
                    Classification: active.Classification,
                    SubmittedAtUtc: active.SubmittedAtUtc,
                    ReviewStatus: active.ReviewStatus,
                    ContentPreview: Preview(active.SubmittedContentRef),
                    SourceFileLink: active.SourceFileLink,
                    MissionId: request.Mission?.Value));
            }
        }

        var ordered = items
            .OrderBy(i => i.ReviewStatus == ContributionReviewStatus.Validated) // à décider d'abord
            .ThenBy(i => i.SubmittedAtUtc)
            .ToList();
        return RequestResult<IReadOnlyList<ContributionReviewItem>>.Ok(ordered);
    }

    // --- US-039 : VALIDER une contribution reçue (DataDoc P03, depuis Submitted). ------------------------

    /// <summary>
    /// Valide la contribution active d'un Draft <see cref="DraftStatus.Submitted"/> : elle devient
    /// sélectionnable pour l'assemblage (R-CON-03). Autorisation SERVEUR (P03 ; 403 sinon), cloisonnement
    /// (refus NEUTRE 404 hors périmètre), transition possible uniquement depuis Submitted (409 sinon),
    /// décision tracée. Idempotence : re-valider une contribution déjà validée → 409 (message actionnable).
    /// </summary>
    public RequestResult ValidateContribution(AccessProfile actor, string draftId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!RequestsCommandPolicy.CanValidateContribution(actor.Role))
        {
            AuditDenied(actor, null, draftId, "ValidateContribution");
            return RequestResult.Forbidden();
        }

        DraftId id;
        try { id = DraftId.Of(draftId); }
        catch (RequestsValidationException) { return RequestResult.NotFound(); }

        LocatedDraft? located;
        try { located = RequestsLocator.FindDraft(_requests, id); }
        catch (RequestsStoreUnavailableException) { return RequestResult.Unavailable(); }

        if (located is null)
            return RequestResult.NotFound();

        // Cloisonnement : refus NEUTRE 404 hors périmètre (non-divulgation, AB-01), tentative journalisée.
        if (!RequestsCloisonnement.CoversDepartment(actor, located.Draft.Department))
        {
            AuditDenied(actor, located.Request.Id.Value, located.Draft.Id.Value, "ValidateContribution");
            return RequestResult.NotFound();
        }

        // La validation n'est possible QUE depuis Submitted (US-039 invariant). Un Draft Pending (jamais
        // soumis / renvoyé), NoInputs ou Annulé n'a rien à valider.
        if (located.Draft.Status != DraftStatus.Submitted)
            return RequestResult.Conflict("La validation n'est possible que sur une contribution soumise (Submitted).");

        var active = LatestContribution(located.Draft.Id);
        if (active is null)
            return RequestResult.Conflict("Aucune contribution à valider pour cette demande.");

        try { active.ValidateForAssembly(actor.ProfileId, _clock.UtcNow); }
        catch (RequestsValidationException ex) { return RequestResult.Conflict(ex.Message); }

        try { _contributions.Save(active); }
        catch (RequestsStoreUnavailableException) { return RequestResult.Unavailable(); }

        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ContributionValidated", located.Request.Id.Value,
            located.Draft.Id.Value, "Recorded", Detail: $"Contribution={active.Id.Value}"));

        return RequestResult.Ok();
    }

    // --- US-094 (ADR-034) : APERÇU d'une contribution individuelle au moment du contrôle (DataDoc P03). -----

    /// <summary>
    /// Aperçu d'une contribution INDIVIDUELLE (grain contribution — US-094 / ADR-034) pour le contrôle avant
    /// décision : texte INTÉGRAL neutralisé (au lieu de l'extrait 280 car. de la file), métadonnées des pièces
    /// jointes (nom/type/taille — jamais <c>ContentRef</c>) et lien source US-046. Réutilise EXACTEMENT les mêmes
    /// gardes que <see cref="ListForReview"/>/<see cref="ValidateContribution"/> :
    /// autorisation SERVEUR P03 (<see cref="FailureKind.Forbidden"/> pour P04/P05, journalisée), cloisonnement
    /// Department (<see cref="RequestsCloisonnement.CoversDepartment"/> → refus <b>NEUTRE 404</b> hors périmètre,
    /// non-divulgation AB-01, journalisé), consultation journalisée en lecture (append-only). Une contribution
    /// introuvable OU hors périmètre OU d'une AUTRE mission renvoie le MÊME 404 neutre (aucun oracle d'existence).
    /// AUCUN flux binaire / appel externe (résidence des données G0 q8) : seules des métadonnées + du texte inerte.
    /// </summary>
    public RequestResult<ContributionPreview> GetContributionPreview(
        AccessProfile actor, string missionId, string contributionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // 1. Autorisation SERVEUR : seul P03 consulte l'aperçu de contrôle (P04/P05 refusés + journalisés).
        if (!RequestsCommandPolicy.CanReviewContributions(actor.Role))
        {
            AuditDenied(actor, null, null, "PreviewContribution");
            return RequestResult<ContributionPreview>.Forbidden();
        }

        // 2. Entrées : un identifiant invalide est indistinct d'un introuvable (404 neutre, aucun oracle).
        MissionRef mission;
        ContributionId cid;
        try
        {
            mission = MissionRef.Of(missionId);
            cid = ContributionId.Of(contributionId);
        }
        catch (RequestsValidationException) { return RequestResult<ContributionPreview>.NotFound(); }

        IReadOnlyList<Contribution> all;
        try { all = _contributions.All(); }
        catch (RequestsStoreUnavailableException) { return RequestResult<ContributionPreview>.Unavailable(); }

        var contribution = all.FirstOrDefault(c => c.Id.Value == cid.Value);
        if (contribution is null)
            return RequestResult<ContributionPreview>.NotFound(); // non-divulgation : introuvable = 404 neutre

        // 3. Localiser le Draft/Request porteur pour vérifier la mission ET le cloisonnement Department.
        LocatedDraft? located;
        try { located = RequestsLocator.FindDraft(_requests, contribution.DraftId); }
        catch (RequestsStoreUnavailableException) { return RequestResult<ContributionPreview>.Unavailable(); }

        // Cohérence de route : la contribution doit relever de la mission demandée. Un décalage renvoie le MÊME
        // refus neutre qu'un introuvable (aucun oracle d'existence — AB-01), sans révéler la mission réelle.
        if (located is null || located.Request.Mission is null || located.Request.Mission.Value != mission.Value)
            return RequestResult<ContributionPreview>.NotFound();

        // 4. Cloisonnement Department : hors périmètre → refus NEUTRE 404 (non-divulgation), tentative journalisée.
        if (!RequestsCloisonnement.CoversDepartment(actor, located.Draft.Department))
        {
            AuditDenied(actor, located.Request.Id.Value, located.Draft.Id.Value, "PreviewContribution");
            return RequestResult<ContributionPreview>.NotFound();
        }

        // 5. Journalisation de la CONSULTATION (qui/quand/quelle contribution) — jamais le contenu (US-094 §Sécurité).
        // Durcissement T-US094-SEC-HARDEN-AUDIT-CLASSIF (threat model, low) : on ADJOINT le niveau de
        // classification (C2/C3) au champ Detail pour permettre l'alerte ciblée sur les consultations C3
        // (métadonnée non sensible — jamais le contenu). Additif, sans changer le fait journalisé.
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ContributionPreviewOpened", located.Request.Id.Value,
            located.Draft.Id.Value, "Recorded",
            Detail: $"Contribution={contribution.Id.Value};Classification={contribution.Classification}"));

        // 6. Projection : métadonnées de pièces jointes SANS ContentRef (ADR-034), texte intégral inerte, lien US-046.
        //    ADR-039 : indicateur/URI de contenu binaire prévisualisable, cohérent avec ContributionContentReader —
        //    previewable SSI la pièce est marquée stockée ET les octets sont encore présents dans le content store.
        var attachments = contribution.Attachments
            .Select((a, index) =>
            {
                var previewable = a.HasStoredContent && _contentStore.TryGet(a.ContentRef, out _);
                return new PreviewAttachment(
                    a.Filename, a.ContentType, a.SizeBytes,
                    IsPreviewable: previewable,
                    // URI GARDÉE : jamais le ContentRef interne — l'index positionnel adresse la pièce jointe.
                    PreviewContentUri: previewable
                        ? $"/api/v1/contributions/{contribution.Id.Value}/attachments/{index}/content"
                        : null);
            })
            .ToList();

        return RequestResult<ContributionPreview>.Ok(new ContributionPreview(
            ContributionId: contribution.Id.Value,
            DepartmentCode: contribution.Department.Code,
            Classification: contribution.Classification,
            FullContent: contribution.SubmittedContentRef,
            Attachments: attachments,
            SourceFileLink: contribution.SourceFileLink));
    }

    /// <summary>Contribution la plus récente d'un Draft (l'active après resoumission — R-INP-05 conserve l'historique).</summary>
    private Contribution? LatestContribution(DraftId draftId)
    {
        var history = _contributions.ForDraft(draftId); // ordonné par SubmittedAtUtc croissant
        return history.Count > 0 ? history[^1] : null;
    }

    private static string Preview(string content)
    {
        var value = content ?? string.Empty;
        return value.Length > PreviewLength ? value[..PreviewLength] + "…" : value;
    }

    private void AuditDenied(AccessProfile actor, string? requestId, string? draftId, string action) =>
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, requestId, draftId, "Denied", "SecurityEvent:Unauthorized"));
}

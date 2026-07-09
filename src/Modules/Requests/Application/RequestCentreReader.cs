using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Read model « Request Centre » côté Department (US-031). Projette, pour la Department du contributeur,
/// SES demandes reçues (statut dérivé, échéance, lien vers la Draft Zone). Cloisonnement SERVEUR RÉEL
/// (R-ACC-03 / R-INP-06) : aucune demande d'une autre Department n'est listable ni recherchable ; les
/// drafts annulés disparaissent des vues actives (US-035). Non-divulgation : un accès direct hors
/// périmètre renvoie NotFound neutre (indistinguable de « n'existe pas », AB-01).
/// </summary>
public sealed class RequestCentreReader
{
    private readonly IInputRequestStore _store;
    private readonly IContributionStore _contributions;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;

    public RequestCentreReader(
        IInputRequestStore store, IContributionStore contributions, IRequestsAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _contributions = contributions ?? throw new ArgumentNullException(nameof(contributions));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Verdict de la porte de révision #1 (US-039) de la contribution ACTIVE d'un Draft, LU depuis
    /// <see cref="Contribution.ReviewStatus"/> — jamais recalculé. Null si aucune contribution matérialisée.
    /// </summary>
    private ContributionReviewStatus? ReviewStatusOf(DraftId draftId)
    {
        var history = _contributions.ForDraft(draftId); // ordonné par SubmittedAtUtc croissant
        return history.Count > 0 ? history[^1].ReviewStatus : null;
    }

    /// <summary>Liste « Mes demandes » de la Department du profil. État Vide = liste vide (indistinguable d'une absence réelle).</summary>
    public RequestResult<IReadOnlyList<RequestCentreItem>> ListMyRequests(AccessProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        // Autorisation : le Request Centre est réservé au contributeur Department (US-031).
        if (!RequestsCommandPolicy.CanReadRequestCentre(profile.Role))
            return RequestResult<IReadOnlyList<RequestCentreItem>>.Forbidden();

        IReadOnlyList<InputRequest> all;
        try
        {
            all = _store.All();
        }
        catch (RequestsStoreUnavailableException)
        {
            return RequestResult<IReadOnlyList<RequestCentreItem>>.Unavailable();
        }

        var now = _clock.UtcNow;
        var items = new List<RequestCentreItem>();
        foreach (var request in all)
        {
            foreach (var draft in request.Drafts)
            {
                // Cloisonnement serveur : uniquement les drafts de la (des) Department(s) du profil.
                if (!RequestsCloisonnement.CoversDepartment(profile, draft.Department))
                    continue;
                // Les drafts annulés disparaissent des vues actives (US-035).
                if (draft.Status == DraftStatus.CancelledByDataDoc)
                    continue;

                items.Add(Project(request, draft, now, ReviewStatusOf(draft.Id)));
            }
        }

        // Tri par échéance croissante (urgence) par défaut — US-031.
        var ordered = items.OrderBy(i => i.SendBy).ToList();
        return RequestResult<IReadOnlyList<RequestCentreItem>>.Ok(ordered);
    }

    /// <summary>
    /// Détail d'une demande reçue par identité de Draft (accès direct — Draft Zone). Refus NEUTRE si le
    /// draft n'existe pas OU n'est pas dans le périmètre de la Department (AB-01 : rien n'indique l'existence).
    /// L'accès autorisé est journalisé (qui, quand, quelle InputRequest).
    /// </summary>
    public RequestResult<RequestCentreItem> GetMyDraft(AccessProfile profile, string draftId)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (!RequestsCommandPolicy.CanReadRequestCentre(profile.Role))
            return RequestResult<RequestCentreItem>.Forbidden();

        DraftId id;
        try { id = DraftId.Of(draftId); }
        catch (RequestsValidationException) { return RequestResult<RequestCentreItem>.NotFound(); }

        LocatedDraft? located;
        try { located = RequestsLocator.FindDraft(_store, id); }
        catch (RequestsStoreUnavailableException) { return RequestResult<RequestCentreItem>.Unavailable(); }

        // Draft absent : rien à refuser → NotFound neutre (aucune trace : pas de ressource, pas de tentative
        // caractérisée sur une ressource existante).
        if (located is null)
            return RequestResult<RequestCentreItem>.NotFound();

        // IDOR (R-INP-06 / AB-01) : accès DIRECT à un draft EXISTANT hors du périmètre du profil. Le refus de
        // LECTURE est JOURNALISÉ (qui / quand / ressource / voie=Direct / verdict=Denied — même sink d'audit que
        // les refus d'écriture), mais la réponse reste NotFound NEUTRE (non-divulgation : indistinguable d'une
        // absence réelle, aucun oracle d'existence).
        if (!RequestsCloisonnement.CoversDepartment(profile, located.Draft.Department))
        {
            AuditDenied(profile, located.Request.Id.Value, located.Draft.Id.Value);
            return RequestResult<RequestCentreItem>.NotFound();
        }

        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, profile.ProfileId, "InputRequestAccessed", located.Request.Id.Value,
            located.Draft.Id.Value, "Recorded", Detail: null));

        return RequestResult<RequestCentreItem>.Ok(
            Project(located.Request, located.Draft, _clock.UtcNow, ReviewStatusOf(located.Draft.Id)));
    }

    /// <summary>Journalise un refus de LECTURE (accès direct hors périmètre) — voie=Direct, verdict=Denied.</summary>
    private void AuditDenied(AccessProfile profile, string requestId, string draftId) =>
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, profile.ProfileId, "InputRequestReadDenied", requestId, draftId,
            "Denied", "SecurityEvent:UnauthorizedDirectRead"));

    private static RequestCentreItem Project(
        InputRequest request, DraftDocument draft, DateTimeOffset now, ContributionReviewStatus? reviewStatus) =>
        new(
            request.Id.Value,
            draft.Id.Value,
            request.Title,
            draft.Deliverable,
            draft.Department.Code,
            DraftStatusProjection.Derive(draft.Status, request.SendBy, now),
            request.SendBy.SendBy,
            request.Classification,
            request.Mission?.Value,
            // US-034 (R-AUDIT-04) : dernier renvoi pour révision projeté vers le contributeur (feedback déjà
            // neutralisé). Rend un Pending POST-renvoi distinct d'un Pending initial dans la Draft Zone.
            draft.LastRevision is { } r ? new RevisionReturnView(r.AtUtc, r.ByProfileId, r.Feedback) : null,
            // US-032 (R-AUDIT-05) : brouillon serveur + sujets restitués à la réouverture (le contributeur
            // ne reperd pas sa saisie). Contenu déjà neutralisé au moment de la sauvegarde.
            draft.WorkingContent,
            draft.ProposedTopics.Count > 0 ? draft.ProposedTopics.ToList() : null,
            // US-039 (R-COHSWEEP-01) : verdict de la contribution active (null si aucune) — jamais recalculé.
            reviewStatus);
}

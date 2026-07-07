using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Transitions du cycle de vie d'un <see cref="DraftDocument"/> pilotées par la couche application :
/// US-033 (déclarer « No Inputs Intended », P04), US-034 (renvoyer pour révision, DataDoc),
/// US-035 (annuler sans suppression physique, DataDoc), US-036 (« Relancer » un Draft encore Pending,
/// DataDoc/Coordinator). Chaque transition applique l'autorisation SERVEUR, le cloisonnement quand
/// pertinent, la conservation de l'historique (R-INP-03/05, R-CON-02) et la journalisation.
/// AUCUNE suppression physique n'est exposée (R-INP-03).
/// </summary>
public sealed class DraftLifecycleService
{
    private readonly IInputRequestStore _requests;
    private readonly IContributionStore _contributions;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;
    private readonly IRequestsNotificationPort _notifications;

    public DraftLifecycleService(
        IInputRequestStore requests, IContributionStore contributions, IRequestsAuditSink audit, IClock clock,
        IRequestsNotificationPort? notifications = null)
    {
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        _contributions = contributions ?? throw new ArgumentNullException(nameof(contributions));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _notifications = notifications ?? NoOpRequestsNotificationPort.Instance;
    }

    // --- US-033 : Déclarer « No Inputs Intended » (P04, depuis Pending uniquement, R-INP-04). ---

    public RequestResult DeclareNoInputs(AccessProfile actor, string draftId, string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!RequestsCommandPolicy.CanDeclareNoInputs(actor.Role))
        {
            AuditDenied(actor, null, draftId, "DeclareNoInputs");
            return RequestResult.Forbidden();
        }

        var located = Locate(draftId, out var earlyExit);
        if (located is null) return earlyExit!;

        // Cloisonnement : une autre Department ne peut pas clore la ligne d'un Draft qui ne lui est pas adressé.
        // Refus NEUTRE (404) et non 403 : un Draft absent et un Draft existant hors périmètre renvoient la MÊME
        // réponse — aucun oracle d'existence (AB-01 / R-INP-06). La tentative reste journalisée côté serveur.
        if (!RequestsCloisonnement.CoversDepartment(actor, located.Draft.Department))
        {
            AuditDenied(actor, located.Request.Id.Value, located.Draft.Id.Value, "DeclareNoInputs");
            return RequestResult.NotFound();
        }

        // Motif optionnel validé/échappé côté serveur s'il est fourni (US-033).
        string? safeReason;
        try { safeReason = RequestsText.SanitizeOptional(reason, "reason"); }
        catch (RequestsValidationException ex) { return RequestResult.Invalid(ex.Field, ex.Message); }

        try { located.Draft.DeclareNoInputs(); }
        catch (RequestsValidationException ex) { return RequestResult.Conflict(ex.Message); }

        return Persist(located.Request, () => _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "NoInputsDeclared", located.Request.Id.Value, located.Draft.Id.Value,
            "Recorded", Detail: safeReason is null ? null : "reason:provided")));
    }

    // --- US-034 : Renvoyer une contribution pour révision (DataDoc, Submitted → Pending, R-INP-05). ---

    public RequestResult ReturnForRevision(AccessProfile actor, string draftId, string? feedback)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!RequestsCommandPolicy.CanReturnForRevision(actor.Role))
        {
            AuditDenied(actor, null, draftId, "ReturnForRevision");
            return RequestResult.Forbidden();
        }

        var located = Locate(draftId, out var earlyExit);
        if (located is null) return earlyExit!;

        try
        {
            // Reset conserve l'historique (append) ; le feedback est neutralisé par le domaine.
            located.Draft.ResetToPending(actor.ProfileId, feedback ?? string.Empty, _clock.UtcNow);
        }
        catch (RequestsValidationException ex)
        {
            return ex.Field == "DraftStatus"
                ? RequestResult.Conflict(ex.Message)
                : RequestResult.Invalid(ex.Field, ex.Message);
        }

        // R-CON-02 : la (les) Contribution(s) du Draft ne sont plus sélectionnables pour l'assemblage
        // (historique conservé, pas d'écrasement — R-INP-05).
        InvalidateContributions(located.Draft.Id);

        return Persist(located.Request, () => _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ContributionResetToPending", located.Request.Id.Value,
            located.Draft.Id.Value, "Recorded", Detail: "feedback:conserved")));
    }

    // --- US-035 : Annuler un Draft sans suppression physique (DataDoc, R-INP-03). ---

    public RequestResult CancelDraft(AccessProfile actor, string draftId, string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!RequestsCommandPolicy.CanCancelRequest(actor.Role))
        {
            AuditDenied(actor, null, draftId, "CancelDraft");
            return RequestResult.Forbidden();
        }

        var located = Locate(draftId, out var earlyExit);
        if (located is null) return earlyExit!;

        string? safeReason;
        try { safeReason = RequestsText.SanitizeOptional(reason, "reason"); }
        catch (RequestsValidationException ex) { return RequestResult.Invalid(ex.Field, ex.Message); }

        try { located.Draft.Cancel(); }
        catch (RequestsValidationException ex) { return RequestResult.Conflict(ex.Message); }

        // Contribution déjà soumise : conservée pour l'audit, rendue non sélectionnable (US-035).
        InvalidateContributions(located.Draft.Id);

        return Persist(located.Request, () => _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "RequestCancelledByDataDoc", located.Request.Id.Value,
            located.Draft.Id.Value, "Recorded", Detail: safeReason is null ? null : "reason:provided")));
    }

    /// <summary>US-035 : annule une demande entière (tous ses drafts actifs) sans suppression physique.</summary>
    public RequestResult CancelRequest(AccessProfile actor, string requestId, string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!RequestsCommandPolicy.CanCancelRequest(actor.Role))
        {
            AuditDenied(actor, requestId, null, "CancelRequest");
            return RequestResult.Forbidden();
        }

        RequestId id;
        try { id = RequestId.Of(requestId); }
        catch (RequestsValidationException) { return RequestResult.NotFound(); }

        InputRequest request;
        try
        {
            if (!_requests.TryGet(id, out request!))
                return RequestResult.NotFound();
        }
        catch (RequestsStoreUnavailableException) { return RequestResult.Unavailable(); }

        var cancelled = request.CancelAllActive();
        foreach (var draftId in cancelled)
            InvalidateContributions(draftId);

        return Persist(request, () => _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "RequestCancelledByDataDoc", request.Id.Value, null,
            "Recorded", Detail: $"CancelledDrafts={cancelled.Count}")));
    }

    // --- US-036 : « Relancer » un Draft encore en attente (DataDoc/Coordinator). ---

    /// <summary>
    /// Émet une relance (échéance approchante) vers les contributeurs autorisés d'un Draft encore
    /// <see cref="DraftStatus.Pending"/>. Autorisation SERVEUR (rôle DataDoc/Coordinator, US-036) +
    /// cloisonnement (le relanceur doit couvrir la Department du Draft). La relance ne divulgue AUCUN
    /// contenu (R-NOT-01) et RESTE dans la plateforme (SEC-REQ-25) : elle réutilise le même port
    /// d'émission BC-09 que « demande reçue » (patron US-037), pas d'e-mail externe (DEC-0015).
    /// Idempotence par instant serveur : chaque relance manuelle produit une notification distincte.
    /// </summary>
    public RequestResult SendReminder(AccessProfile actor, string draftId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // Autorisation : seul un rôle « côté DataDoc » (P03/P05) qui pilote le suivi peut relancer (US-036).
        if (!RequestsCommandPolicy.CanTrackRequests(actor.Role))
        {
            AuditDenied(actor, null, draftId, "SendReminder");
            return RequestResult.Forbidden();
        }

        var located = Locate(draftId, out var earlyExit);
        if (located is null) return earlyExit!;

        // Cloisonnement : on ne relance que dans son périmètre autorisé (R-ACC / R-INP-06).
        // Refus NEUTRE (404) : ne révèle pas l'existence d'un Draft hors périmètre (non-divulgation).
        if (!RequestsCloisonnement.CoversDepartment(actor, located.Draft.Department))
        {
            AuditDenied(actor, located.Request.Id.Value, located.Draft.Id.Value, "SendReminder");
            return RequestResult.NotFound();
        }

        // Machine à états : une relance n'a de sens que sur un Draft encore en attente d'une contribution.
        // Un Draft soumis / « no inputs » / annulé n'est pas relançable (conflit actionnable côté UI).
        if (located.Draft.Status != DraftStatus.Pending)
            return RequestResult.Conflict("La demande n'est plus en attente d'une contribution ; aucune relance n'est nécessaire.");

        // Émission plateforme BC-09 (US-037) : « échéance approchante », cloisonnée à la Department du Draft
        // (audience de portée, aucun destinataire nominal), aucune donnée sensible (R-NOT-01). Groupe RUX6 =
        // mission si présente, sinon identité de la demande. Clé horodatée serveur → relances successives distinctes.
        _notifications.Emit(new RequestNotification(
            IdempotencyKey: $"reminder-{located.Draft.Id.Value}-{_clock.UtcNow.UtcTicks}",
            TypeCode: RequestsNotificationCodes.RequestDeadlineApproaching,
            MissionId: located.Request.Mission?.Value ?? located.Request.Id.Value,
            MissionLabel: located.Request.Title,
            OwnerDepartment: located.Draft.Department,
            Confidentiality: located.Request.Classification));

        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "RequestReminderSent", located.Request.Id.Value, located.Draft.Id.Value,
            "Recorded", Detail: $"Department={located.Draft.Department.Code}"));

        return RequestResult.Ok();
    }

    // --- US-032 : Enregistrer le brouillon serveur (Contributeur Department, R-AUDIT-05). ---

    /// <summary>
    /// Enregistre le brouillon d'une contribution SANS la soumettre (US-032, R-AUDIT-05) : le contenu de
    /// travail et les sujets proposés sont persistés, le Draft reste <see cref="DraftStatus.Pending"/>,
    /// AUCUNE <see cref="Contribution"/> n'est créée et AUCUN événement de soumission n'est émis. Autorisation
    /// SERVEUR (rôle contributeur P04) + cloisonnement (refus NEUTRE 404 hors périmètre — non-divulgation,
    /// AB-01, tentative journalisée). Restitué au contributeur par le read model à la réouverture.
    /// </summary>
    public RequestResult SaveDraft(AccessProfile actor, string draftId, string? content, IReadOnlyList<string>? proposedTopics)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!RequestsCommandPolicy.CanContribute(actor.Role))
        {
            AuditDenied(actor, null, draftId, "SaveDraft");
            return RequestResult.Forbidden();
        }

        var located = Locate(draftId, out var earlyExit);
        if (located is null) return earlyExit!;

        // Cloisonnement : le contributeur doit être rattaché à la Department du Draft (R-INP-06). Refus NEUTRE
        // 404 (indistinguable d'une inexistence) + tentative journalisée — même contrat que la soumission.
        if (!RequestsCloisonnement.CoversDepartment(actor, located.Draft.Department))
        {
            AuditDenied(actor, located.Request.Id.Value, located.Draft.Id.Value, "SaveDraft");
            return RequestResult.NotFound();
        }

        try
        {
            located.Draft.SaveWork(content, proposedTopics ?? Array.Empty<string>());
        }
        catch (RequestsValidationException ex)
        {
            return ex.Field == "DraftStatus"
                ? RequestResult.Conflict(ex.Message)
                : RequestResult.Invalid(ex.Field, ex.Message);
        }

        return Persist(located.Request, () => _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ContributionDraftSaved", located.Request.Id.Value,
            located.Draft.Id.Value, "Recorded", Detail: null)));
    }

    // --- Helpers partagés. ---

    private LocatedDraft? Locate(string draftId, out RequestResult? earlyExit)
    {
        earlyExit = null;
        DraftId id;
        try { id = DraftId.Of(draftId); }
        catch (RequestsValidationException) { earlyExit = RequestResult.NotFound(); return null; }

        try
        {
            var located = RequestsLocator.FindDraft(_requests, id);
            if (located is null) { earlyExit = RequestResult.NotFound(); return null; }
            return located;
        }
        catch (RequestsStoreUnavailableException)
        {
            earlyExit = RequestResult.Unavailable();
            return null;
        }
    }

    private void InvalidateContributions(DraftId draftId)
    {
        foreach (var contribution in _contributions.ForDraft(draftId))
        {
            if (contribution.SelectableForAssembly)
            {
                contribution.InvalidateForAssembly();
                _contributions.Save(contribution);
            }
        }
    }

    private RequestResult Persist(InputRequest request, Action onSaved)
    {
        try
        {
            _requests.Save(request);
        }
        catch (RequestsStoreUnavailableException)
        {
            return RequestResult.Unavailable();
        }
        onSaved();
        return RequestResult.Ok();
    }

    private void AuditDenied(AccessProfile actor, string? requestId, string? draftId, string action) =>
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, requestId, draftId, "Denied", "SecurityEvent:Unauthorized"));
}

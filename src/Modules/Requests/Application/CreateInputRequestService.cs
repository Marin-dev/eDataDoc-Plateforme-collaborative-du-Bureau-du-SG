using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Commande de création d'une demande d'inputs (US-030). Champs bruts issus du formulaire : la
/// validation et la neutralisation sont faites par le domaine. Aucun horodatage/auteur n'est pris du
/// client (résolus serveur).
/// </summary>
public sealed record CreateInputRequestCommand
{
    public string? MissionId { get; init; }
    public string? MeetingRef { get; init; }
    public required string? Title { get; init; }
    public required string? Deliverables { get; init; }
    public required string? Topic { get; init; }
    public string? Audience { get; init; }
    public string? TypeOfSpeech { get; init; }
    public string? Length { get; init; }
    public string? Comments { get; init; }
    public required IReadOnlyList<string> TargetDepartmentCodes { get; init; }
    public required DateTimeOffset SendBy { get; init; }

    /// <summary>Classification à la saisie (C1 par défaut, élevable — US-030).</summary>
    public ConfidentialityLevel Classification { get; init; } = ConfidentialityLevel.PublicInternal;
}

/// <summary>
/// Service applicatif US-030 : crée une <see cref="InputRequest"/> et génère un
/// <see cref="DraftDocument"/> Pending par Department ciblée (R-INP-01/02). Autorisation SERVEUR
/// (rôle DataDoc P03/P05), validation des entrées (SEC-REQ-19, AB-08 : XSS neutralisé), échéance
/// future, journalisation de la création (qui, quand, Departments, RequestId).
/// </summary>
public sealed class CreateInputRequestService
{
    private readonly IInputRequestStore _store;
    private readonly IRequestIdFactory _ids;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;
    private readonly IRequestsNotificationPort _notifications;
    private readonly IMissionRequestLinkPort _missionLink;
    private readonly IInputRequestDraftStore _drafts;

    public CreateInputRequestService(
        IInputRequestStore store, IRequestIdFactory ids, IRequestsAuditSink audit, IClock clock,
        IRequestsNotificationPort? notifications = null,
        IMissionRequestLinkPort? missionLink = null,
        IInputRequestDraftStore? draftStore = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _notifications = notifications ?? NoOpRequestsNotificationPort.Instance;
        _missionLink = missionLink ?? NoOpMissionRequestLinkPort.Instance;
        _drafts = draftStore ?? new Infrastructure.InMemoryInputRequestDraftStore();
    }

    /// <summary>
    /// US-030 (R-AUDIT-09) : ENREGISTRER COMME BROUILLON — persiste la saisie SANS émettre la demande. La
    /// demande reste au stade brouillon : aucun <see cref="DraftDocument"/> généré, aucune notification, aucun
    /// rattachement mission. Autorisation SERVEUR (rôle DataDoc P03/P05, refus par défaut). Un brouillon peut
    /// être incomplet (les invariants R-INP-01 ne sont vérifiés qu'à l'ÉMISSION via <see cref="Create"/>).
    /// </summary>
    public RequestResult<SavedInputRequestDraft> SaveDraft(AccessProfile actor, CreateInputRequestCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        if (!RequestsCommandPolicy.CanCreateRequest(actor.Role))
        {
            AuditDenied(actor, requestId: null, "SaveRequestDraft");
            return RequestResult<SavedInputRequestDraft>.Forbidden();
        }

        var draft = new SavedInputRequestDraft(
            DraftRef: _ids.NewRequestId(),
            SavedByProfileId: actor.ProfileId,
            SavedAtUtc: _clock.UtcNow,
            Title: command.Title,
            MissionId: command.MissionId,
            Deliverables: command.Deliverables,
            Topic: command.Topic,
            Audience: command.Audience,
            TypeOfSpeech: command.TypeOfSpeech,
            Length: command.Length,
            Comments: command.Comments,
            TargetDepartmentCodes: command.TargetDepartmentCodes ?? Array.Empty<string>(),
            SendBy: command.SendBy == default ? null : command.SendBy,
            Classification: command.Classification);

        try
        {
            _drafts.Save(draft);
        }
        catch (RequestsStoreUnavailableException)
        {
            return RequestResult<SavedInputRequestDraft>.Unavailable();
        }

        // Journalisation : brouillon sauvegardé (Unsent) — AUCUNE émission (pas d'InputRequestIssued, pas de notif).
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "InputRequestDraftSaved", draft.DraftRef, null, "Recorded",
            Detail: "Unsent"));

        return RequestResult<SavedInputRequestDraft>.Ok(draft);
    }

    public RequestResult<InputRequest> Create(AccessProfile actor, CreateInputRequestCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation serveur (refus par défaut) — US-030.
        if (!RequestsCommandPolicy.CanCreateRequest(actor.Role))
        {
            AuditDenied(actor, requestId: null, "CreateRequest");
            return RequestResult<InputRequest>.Forbidden();
        }

        // 2. Construction + validation par le domaine (R-INP-01/02, échéance future, neutralisation).
        InputRequest request;
        try
        {
            var departments = ParseDepartments(command.TargetDepartmentCodes);
            var deadline = Deadline.Create(command.SendBy, _clock.UtcNow);
            var mission = command.MissionId is null ? null : MissionRef.Of(command.MissionId);

            request = InputRequest.Create(
                RequestId.Of(_ids.NewRequestId()),
                mission,
                command.MeetingRef,
                command.Title, command.Deliverables, command.Topic,
                command.Audience, command.TypeOfSpeech, command.Length, command.Comments,
                departments, deadline, command.Classification,
                _ids.NewDraftId);
        }
        catch (RequestsValidationException ex)
        {
            return RequestResult<InputRequest>.Invalid(ex.Field, ex.Message);
        }
        catch (ArgumentException ex)
        {
            // Department.Of avec code vide → entrée invalide (R-INP-06 : identifiant validé).
            return RequestResult<InputRequest>.Invalid("TargetDepartments", ex.Message);
        }

        // 3. Persistance (état Erreur si indisponible ; la saisie n'est pas perdue côté client).
        try
        {
            _store.Save(request);
        }
        catch (RequestsStoreUnavailableException)
        {
            return RequestResult<InputRequest>.Unavailable();
        }

        // 3.b Intégration BC-03 → BC-02 (schemas-integration.md §BC-02↔BC-03) : référencer la demande dans le
        //     MissionWorkspace de la mission pour alimenter le compteur « Demandes d'inputs » de l'espace mission
        //     (US-021). Fait APRÈS la sauvegarde de la demande (source de vérité) : le workspace ne pointe jamais
        //     vers une demande non persistée (aucune référence orpheline). Référence par IDENTITÉ seule (contrat
        //     modulaire, aucun objet BC-02 traversé). No-op gracieux côté BC-02 si la mission n'est pas
        //     provisionnée ; ici on n'appelle que si la demande vise effectivement une mission (MissionId non vide).
        if (request.Mission is not null)
            _missionLink.LinkInputRequest(request.Mission.Value, request.Id.Value);

        // 4. Journalisation : demande émise + un événement par Draft créé (R-INP-02, catalogue BC-10).
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "InputRequestIssued", request.Id.Value, null, "Recorded",
            Detail: $"Departments={request.Drafts.Count};Classification={request.Classification}"));
        foreach (var draft in request.Drafts)
        {
            _audit.Record(new RequestsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "DraftDocumentCreated", request.Id.Value, draft.Id.Value,
                "Recorded", Detail: $"Department={draft.Department.Code}"));

            // 5. Émission plateforme (BC-09) : « demande reçue » par Department ciblée (US-005/037). Idempotent
            //    (clé déterministe). Cloisonnée à la Department du Draft (audience de portée). Aucune donnée
            //    sensible (R-NOT-01). Le groupe RUX6 = mission si présente, sinon identité de la demande.
            _notifications.Emit(new RequestNotification(
                IdempotencyKey: $"req-{request.Id.Value}-{draft.Department.Code}-received",
                TypeCode: RequestsNotificationCodes.InputRequestReceived,
                MissionId: request.Mission?.Value ?? request.Id.Value,
                MissionLabel: request.Title,
                OwnerDepartment: draft.Department,
                Confidentiality: request.Classification));
        }

        return RequestResult<InputRequest>.Ok(request);
    }

    private static IReadOnlyCollection<Department> ParseDepartments(IReadOnlyList<string>? codes)
    {
        if (codes is null || codes.Count == 0)
            throw new RequestsValidationException(
                "TargetDepartments", "Au moins une Department doit être ciblée (R-INP-01).");
        return codes.Select(Department.Of).ToList();
    }

    private void AuditDenied(AccessProfile actor, string? requestId, string action) =>
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, requestId, null, "Denied", "SecurityEvent:Unauthorized"));
}

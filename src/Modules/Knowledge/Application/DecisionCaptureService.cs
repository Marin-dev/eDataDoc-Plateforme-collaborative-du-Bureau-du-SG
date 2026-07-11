using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>
/// Commande de capture d'un Decision Record (US-070). Le <see cref="Type"/> est reçu en CHAÎNE (frontière API)
/// et validé contre l'énumération fermée <see cref="DecisionType"/> : une valeur hors énumération est rejetée
/// (abuse case). <see cref="Description"/> est obligatoire ; <see cref="Owner"/> et <see cref="DueDate"/> optionnels.
/// </summary>
public sealed record CaptureDecisionCommand
{
    public required string MissionId { get; init; }
    public required string Type { get; init; }
    public required string Description { get; init; }
    public string? Owner { get; init; }
    public DateTimeOffset? DueDate { get; init; }
}

/// <summary>
/// Service applicatif US-070 : capturer de façon structurée et tracée les décisions/outcomes post-mission,
/// en remplacement du shadow IT (WhatsApp/e-mail).
///
/// Chaîne de gardes (toutes CÔTÉ SERVEUR) :
///   1. Autorisation rôle P03/P05 (<see cref="KnowledgeCommandPolicy.CanCaptureDecision"/>) ; sinon 403 journalisé.
///   2. Autorisation sur la mission (port BC-08 <see cref="IMissionAccessPolicy"/>) ; sinon 403 NEUTRE journalisé
///      (aucune fuite d'existence de la mission).
///   3. Validation : type ∈ énumération, description non vide, dueDate bien formée (SEC-REQ-19).
///
/// Sur succès : la capture est journalisée (auteur, mission, horodatage — R-DEC-01, BC-10) et aucune donnée
/// ne transite hors de la plateforme. En cas d'échec de sauvegarde : état Erreur récupérable (la saisie n'est
/// pas perdue côté appelant), aucun enregistrement partiel.
/// </summary>
public sealed class DecisionCaptureService
{
    private readonly IDecisionRecordStore _store;
    private readonly IMissionAccessPolicy _access;
    private readonly IKnowledgeIdFactory _ids;
    private readonly IKnowledgeAuditSink _audit;
    private readonly IClock _clock;

    public DecisionCaptureService(
        IDecisionRecordStore store, IMissionAccessPolicy access, IKnowledgeIdFactory ids,
        IKnowledgeAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public KnowledgeResult<DecisionRecordView> Capture(AccessProfile actor, CaptureDecisionCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        MissionRef mission;
        try { mission = MissionRef.Of(command.MissionId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<DecisionRecordView>.Invalid(ex.Field, ex.Message); }

        // 1. Autorisation rôle (décision serveur).
        if (!KnowledgeCommandPolicy.CanCaptureDecision(actor.Role))
        {
            Deny(actor, mission.Value, "DecisionCaptureAttempt", "SecurityEvent:UnauthorizedCapture");
            return KnowledgeResult<DecisionRecordView>.Forbidden();
        }

        // 2. Autorisation sur la mission (port BC-08). Refus NEUTRE, sans fuite d'existence.
        if (!_access.IsAuthorizedOnMission(actor, mission))
        {
            Deny(actor, mission.Value, "DecisionCaptureAttempt", "SecurityEvent:MissionAccessDenied");
            return KnowledgeResult<DecisionRecordView>.Forbidden();
        }

        // 3. Validation : type ∈ énumération fermée (abuse case si hors énumération).
        if (!Enum.TryParse<DecisionType>(command.Type, ignoreCase: false, out var type) || !Enum.IsDefined(type))
        {
            Deny(actor, mission.Value, "DecisionCaptureAttempt", "SecurityEvent:InvalidDecisionType");
            return KnowledgeResult<DecisionRecordView>.Invalid("type", "Type de décision invalide (Commitment | Decision | FollowUpAction).");
        }

        DecisionRecord record;
        try
        {
            record = DecisionRecord.Capture(
                DecisionRecordId.Of(_ids.NewDecisionId()), mission, type,
                command.Description, command.Owner, command.DueDate,
                capturedBy: actor.ProfileId, capturedAt: _clock.UtcNow);
        }
        catch (KnowledgeValidationException ex)
        {
            return KnowledgeResult<DecisionRecordView>.Invalid(ex.Field, ex.Message);
        }

        try { _store.Save(record); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<DecisionRecordView>.Unavailable(); }

        // Journalisation (R-DEC-01, BC-10) : auteur, mission, horodatage.
        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, "OutcomeCaptured", record.Id.Value, "Recorded",
            $"mission={mission.Value};type={type}"));

        return KnowledgeResult<DecisionRecordView>.Ok(ToView(record));
    }

    /// <summary>Liste les décisions capturées pour une mission (sert l'état Vide de US-070). Autorisation mission requise.</summary>
    public KnowledgeResult<IReadOnlyList<DecisionRecordView>> ListForMission(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<IReadOnlyList<DecisionRecordView>>.Invalid(ex.Field, ex.Message); }

        if (!_access.IsAuthorizedOnMission(actor, mission))
        {
            Deny(actor, mission.Value, "DecisionListAttempt", "SecurityEvent:MissionAccessDenied");
            return KnowledgeResult<IReadOnlyList<DecisionRecordView>>.Forbidden();
        }

        IReadOnlyList<DecisionRecord> records;
        try { records = _store.ForMission(mission); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<IReadOnlyList<DecisionRecordView>>.Unavailable(); }

        return KnowledgeResult<IReadOnlyList<DecisionRecordView>>.Ok(records.Select(ToView).ToList());
    }

    private static DecisionRecordView ToView(DecisionRecord r) =>
        new(r.Id.Value, r.Mission.Value, r.Type, r.Description, r.Owner, r.DueDate, r.CapturedBy, r.CapturedAt);

    private void Deny(AccessProfile actor, string? target, string evt, string detail) =>
        _audit.Record(new KnowledgeAuditEntry(_clock.UtcNow, actor.ProfileId, evt, target, "Denied", detail));
}

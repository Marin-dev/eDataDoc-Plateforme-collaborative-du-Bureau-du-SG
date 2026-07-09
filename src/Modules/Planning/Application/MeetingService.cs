using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>Commande d'ajout d'une réunion à une mission (US-023).</summary>
public sealed record AddMeetingCommand
{
    public required string EngagementId { get; init; }
    public required string? Title { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}

/// <summary>Commande de mise à jour d'une réunion existante (US-023).</summary>
public sealed record UpdateMeetingCommand
{
    public required string EngagementId { get; init; }
    public required string MeetingId { get; init; }
    public required string? Title { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}

/// <summary>
/// Service applicatif US-023 : ajouter / modifier / supprimer les réunions PRÉ-MISSION d'un engagement.
///
/// Chaque <see cref="Meeting"/> créée ici porte l'<see cref="Engagement"/> (R-MTG-02) et hérite de sa
/// classification (R-MTG-05, non stockée). Autorisation SERVEUR (P03/P05) ; toute tentative non autorisée
/// (ex. P06) est refusée et journalisée. Intitulé neutralisé (anti-XSS), créneau validé. La suppression
/// d'une réunion n'affecte pas les autres.
///
/// ADR-037 : une fois la mission provisionnée, la gestion des réunions se fait DEPUIS L'ESPACE MISSION
/// (voir <see cref="MissionMeetingService"/>). Ce service reste la surface de la phase pré-mission
/// (engagement non encore provisionné).
/// </summary>
public sealed class MeetingService
{
    private readonly IEngagementStore _store;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;
    private readonly IEngagementIdFactory _meetingIds;

    public MeetingService(IEngagementStore store, IPlanningAuditSink audit, IClock clock, IEngagementIdFactory meetingIds)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _meetingIds = meetingIds ?? throw new ArgumentNullException(nameof(meetingIds));
    }

    public PlanningResult<Meeting> Add(AccessProfile actor, AddMeetingCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        if (!Authorize(actor, command.EngagementId, "MeetingAddAttempt"))
            return PlanningResult<Meeting>.Forbidden();

        if (!TryLoad(command.EngagementId, out var engagement, out var loadErr))
            return loadErr!;

        Meeting meeting;
        try
        {
            var slot = MeetingSlot.Create(command.Start, command.End);
            meeting = engagement.AddMeeting(MeetingId.Of(_meetingIds.NewId()), command.Title, slot);
        }
        catch (PlanningValidationException ex)
        {
            return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message);
        }

        if (!TrySave(engagement, out var saveErr))
            return saveErr!;

        AuditOk(actor, engagement.Id.Value, "MeetingAdded", meeting.Id.Value);
        return PlanningResult<Meeting>.Ok(meeting);
    }

    public PlanningResult<Meeting> Update(AccessProfile actor, UpdateMeetingCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        if (!Authorize(actor, command.EngagementId, "MeetingUpdateAttempt"))
            return PlanningResult<Meeting>.Forbidden();

        if (!TryLoad(command.EngagementId, out var engagement, out var loadErr))
            return loadErr!;

        Meeting meeting;
        try
        {
            var slot = MeetingSlot.Create(command.Start, command.End);
            meeting = engagement.UpdateMeeting(MeetingId.Of(command.MeetingId), command.Title, slot);
        }
        catch (PlanningValidationException ex)
        {
            return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message);
        }

        if (!TrySave(engagement, out var saveErr))
            return saveErr!;

        AuditOk(actor, engagement.Id.Value, "MeetingUpdated", meeting.Id.Value);
        return PlanningResult<Meeting>.Ok(meeting);
    }

    public PlanningResult Remove(AccessProfile actor, string engagementId, string meetingId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!Authorize(actor, engagementId, "MeetingRemoveAttempt"))
            return PlanningResult.Forbidden();

        EngagementId id;
        MeetingId mid;
        try { id = EngagementId.Of(engagementId); mid = MeetingId.Of(meetingId); }
        catch (PlanningValidationException ex) { return PlanningResult.Invalid(ex.Field, ex.Message); }

        if (!_store.TryGet(id, out var engagement))
            return PlanningResult.NotFound();

        if (!engagement.RemoveMeeting(mid))
            return PlanningResult.NotFound();

        try { _store.Save(engagement); }
        catch (EngagementStoreUnavailableException) { return PlanningResult.Unavailable(); }

        AuditOk(actor, engagement.Id.Value, "MeetingRemoved", mid.Value);
        return PlanningResult.Ok();
    }

    // --- Helpers ---

    private bool Authorize(AccessProfile actor, string engagementId, string attemptEvent)
    {
        if (EngagementCommandPolicy.CanManageMeetings(actor.Role))
            return true;
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, attemptEvent, engagementId, "Denied", "SecurityEvent:UnauthorizedMeetingOp"));
        return false;
    }

    private bool TryLoad(string engagementId, out Engagement engagement, out PlanningResult<Meeting>? error)
    {
        engagement = null!;
        error = null;
        EngagementId id;
        try { id = EngagementId.Of(engagementId); }
        catch (PlanningValidationException ex) { error = PlanningResult<Meeting>.Invalid(ex.Field, ex.Message); return false; }

        if (!_store.TryGet(id, out engagement))
        {
            error = PlanningResult<Meeting>.NotFound();
            return false;
        }
        return true;
    }

    private bool TrySave(Engagement engagement, out PlanningResult<Meeting>? error)
    {
        error = null;
        try { _store.Save(engagement); return true; }
        catch (EngagementStoreUnavailableException) { error = PlanningResult<Meeting>.Unavailable(); return false; }
    }

    private void AuditOk(AccessProfile actor, string engagementId, string evt, string meetingId) =>
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, evt, engagementId, "Recorded", $"meeting={meetingId}"));
}

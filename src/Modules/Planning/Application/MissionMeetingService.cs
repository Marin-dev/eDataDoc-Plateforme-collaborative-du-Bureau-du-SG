using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>Commande d'ajout d'une réunion MISSION-ONLY (ADR-037, R-MTG-04) — créée sur la mission.</summary>
public sealed record AddMissionMeetingCommand
{
    public required string MissionId { get; init; }
    public required string? Title { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}

/// <summary>Commande de mise à jour d'une réunion d'une mission (mission-only OU héritée de l'engagement).</summary>
public sealed record UpdateMissionMeetingCommand
{
    public required string MissionId { get; init; }
    public required string MeetingId { get; init; }
    public required string? Title { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}

/// <summary>Vue de lecture d'une réunion de la mission (union héritées + mission-only). Libellés FR portés par l'UI.</summary>
public sealed record MissionMeetingItem(
    string MeetingId,
    string Title,
    DateTimeOffset Start,
    DateTimeOffset End,
    string? EngagementId,
    bool IsMissionOnly);

/// <summary>
/// Service applicatif ADR-037 (T-MTG-01) : GESTION des réunions DEPUIS L'ESPACE MISSION.
///
/// La liste d'une mission est l'UNION (R-MTG-03 + R-MTG-04) :
///   · réunions HÉRITÉES de l'engagement au provisioning (portées par l'agrégat <see cref="Engagement"/>,
///     stampées du <c>MissionId</c>), et
///   · réunions MISSION-ONLY (créées directement sur la mission, stockées dans <see cref="IMeetingStore"/>).
///
/// Autorisation SERVEUR (P03/P05, <see cref="EngagementCommandPolicy.CanManageMeetings"/>) ; toute tentative
/// non autorisée est refusée et journalisée (abuse case). Intitulé neutralisé (anti-XSS), créneau validé
/// (R-MTG-06). La classification est HÉRITÉE de la mission/engagement (R-MTG-05), jamais stockée sur la
/// réunion. À chaque ajout/suppression mission-only, le <c>meetingCount</c> de l'espace mission est tenu
/// cohérent via le port <see cref="IMissionMeetingRefSink"/> (union), pour l'Aperçu ET l'onglet (ADR-035).
/// </summary>
public sealed class MissionMeetingService
{
    private readonly IEngagementStore _engagements;
    private readonly IMeetingStore _meetings;
    private readonly IMissionMeetingRefSink _refSink;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;
    private readonly IEngagementIdFactory _meetingIds;

    public MissionMeetingService(
        IEngagementStore engagements, IMeetingStore meetings, IMissionMeetingRefSink refSink,
        IPlanningAuditSink audit, IClock clock, IEngagementIdFactory meetingIds)
    {
        _engagements = engagements ?? throw new ArgumentNullException(nameof(engagements));
        _meetings = meetings ?? throw new ArgumentNullException(nameof(meetings));
        _refSink = refSink ?? throw new ArgumentNullException(nameof(refSink));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _meetingIds = meetingIds ?? throw new ArgumentNullException(nameof(meetingIds));
    }

    /// <summary>
    /// R-MTG-03 (propagation au provisioning, US-020) : rattache TOUTES les réunions de l'engagement source
    /// à la mission (ajout du <c>MissionId</c>, pas de déplacement ni duplication). Idempotent. Appelé DANS
    /// l'opération de provisioning (BC-02). Renvoie le NOMBRE de réunions liées à la mission après propagation
    /// (union = réunions héritées ; les mission-only seront ajoutées ensuite), pour aligner le <c>meetingCount</c>.
    /// </summary>
    public PlanningResult<int> PropagateEngagementMeetingsToMission(string engagementId, string missionId)
    {
        EngagementId engId;
        MeetingMissionId misId;
        try { engId = EngagementId.Of(engagementId); misId = MeetingMissionId.Of(missionId); }
        catch (PlanningValidationException ex) { return PlanningResult<int>.Invalid(ex.Field, ex.Message); }

        Engagement engagement;
        try
        {
            if (!_engagements.TryGet(engId, out engagement))
                return PlanningResult<int>.Ok(0); // pas d'engagement source → rien à propager (mission-only possible ensuite).
        }
        catch (EngagementStoreUnavailableException) { return PlanningResult<int>.Unavailable(); }

        IReadOnlyList<MeetingId> newlyLinked;
        try { newlyLinked = engagement.LinkMeetingsToMission(misId); }
        catch (PlanningValidationException ex) { return PlanningResult<int>.Invalid(ex.Field, ex.Message); }

        try { _engagements.Save(engagement); }
        catch (EngagementStoreUnavailableException) { return PlanningResult<int>.Unavailable(); }

        // Journalisation MeetingLinkedToMission (BC-10 : qui/quand/quelle mission) + cohérence meetingCount.
        foreach (var meetingId in newlyLinked)
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, "system", "MeetingLinkedToMission", engagement.Id.Value, "Recorded", $"mission={misId.Value};meeting={meetingId.Value}"));
            _refSink.Register(misId.Value, meetingId.Value);
        }

        return PlanningResult<int>.Ok(engagement.Meetings.Count);
    }

    /// <summary>Liste UNION des réunions d'une mission (héritées + mission-only). Le cloisonnement est appliqué EN AMONT.</summary>
    public PlanningResult<IReadOnlyList<MissionMeetingItem>> List(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MeetingMissionId misId;
        try { misId = MeetingMissionId.Of(missionId); }
        catch (PlanningValidationException ex) { return PlanningResult<IReadOnlyList<MissionMeetingItem>>.Invalid(ex.Field, ex.Message); }

        List<MissionMeetingItem> items;
        try
        {
            var inherited = _engagements.All()
                .SelectMany(e => e.Meetings)
                .Where(m => m.MissionId is not null && m.MissionId == misId)
                .Select(ToItem);
            var missionOnly = _meetings.ByMission(misId).Select(ToItem);
            items = inherited.Concat(missionOnly)
                .GroupBy(i => i.MeetingId)
                .Select(g => g.First())
                .OrderBy(i => i.Start)
                .ToList();
        }
        catch (EngagementStoreUnavailableException) { return PlanningResult<IReadOnlyList<MissionMeetingItem>>.Unavailable(); }
        catch (MeetingStoreUnavailableException) { return PlanningResult<IReadOnlyList<MissionMeetingItem>>.Unavailable(); }

        return PlanningResult<IReadOnlyList<MissionMeetingItem>>.Ok(items);
    }

    /// <summary>Ajoute une réunion MISSION-ONLY (R-MTG-04) sur la mission. Autorisation P03/P05 (décision serveur).</summary>
    public PlanningResult<Meeting> Add(AccessProfile actor, AddMissionMeetingCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        if (!Authorize(actor, command.MissionId, "MissionMeetingAddAttempt"))
            return PlanningResult<Meeting>.Forbidden();

        MeetingMissionId misId;
        try { misId = MeetingMissionId.Of(command.MissionId); }
        catch (PlanningValidationException ex) { return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message); }

        Meeting meeting;
        try
        {
            var slot = MeetingSlot.Create(command.Start, command.End);
            meeting = Meeting.Create(MeetingId.Of(_meetingIds.NewId()), engagementId: null, missionId: misId, command.Title, slot);
        }
        catch (PlanningValidationException ex) { return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message); }

        try { _meetings.Save(meeting); }
        catch (MeetingStoreUnavailableException) { return PlanningResult<Meeting>.Unavailable(); }

        // Cohérence meetingCount de l'espace mission (union) : l'Aperçu et l'onglet comptent la même chose.
        _refSink.Register(misId.Value, meeting.Id.Value);

        AuditOk(actor, misId.Value, "MissionMeetingAdded", meeting.Id.Value);
        return PlanningResult<Meeting>.Ok(meeting);
    }

    /// <summary>Édite une réunion de la mission (mission-only OU héritée de l'engagement). Autorisation P03/P05.</summary>
    public PlanningResult<Meeting> Update(AccessProfile actor, UpdateMissionMeetingCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        if (!Authorize(actor, command.MissionId, "MissionMeetingUpdateAttempt"))
            return PlanningResult<Meeting>.Forbidden();

        MeetingMissionId misId;
        MeetingId meetId;
        try { misId = MeetingMissionId.Of(command.MissionId); meetId = MeetingId.Of(command.MeetingId); }
        catch (PlanningValidationException ex) { return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message); }

        MeetingSlot slot;
        try { slot = MeetingSlot.Create(command.Start, command.End); }
        catch (PlanningValidationException ex) { return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message); }

        // 1) Réunion mission-only ?
        try
        {
            if (_meetings.TryGet(meetId, out var missionOnly) && missionOnly.MissionId is not null && missionOnly.MissionId == misId)
            {
                try { missionOnly.Update(command.Title, slot); }
                catch (PlanningValidationException ex) { return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message); }
                try { _meetings.Save(missionOnly); }
                catch (MeetingStoreUnavailableException) { return PlanningResult<Meeting>.Unavailable(); }
                AuditOk(actor, misId.Value, "MissionMeetingUpdated", meetId.Value);
                return PlanningResult<Meeting>.Ok(missionOnly);
            }
        }
        catch (MeetingStoreUnavailableException) { return PlanningResult<Meeting>.Unavailable(); }

        // 2) Réunion héritée de l'engagement (portant CE MissionId) ?
        Engagement? owner;
        try
        {
            owner = _engagements.All().FirstOrDefault(e =>
                e.Meetings.Any(m => m.Id == meetId && m.MissionId is not null && m.MissionId == misId));
        }
        catch (EngagementStoreUnavailableException) { return PlanningResult<Meeting>.Unavailable(); }

        if (owner is null)
            return PlanningResult<Meeting>.NotFound(); // réunion introuvable sur cette mission (neutre, R-MTG-05).

        Meeting updated;
        try { updated = owner.UpdateMeeting(meetId, command.Title, slot); }
        catch (PlanningValidationException ex) { return PlanningResult<Meeting>.Invalid(ex.Field, ex.Message); }

        try { _engagements.Save(owner); }
        catch (EngagementStoreUnavailableException) { return PlanningResult<Meeting>.Unavailable(); }

        AuditOk(actor, misId.Value, "MissionMeetingUpdated", meetId.Value);
        return PlanningResult<Meeting>.Ok(updated);
    }

    /// <summary>
    /// Supprime une réunion MISSION-ONLY d'une mission. Une réunion HÉRITÉE de l'engagement ne se supprime pas
    /// depuis la mission (elle appartient aussi à l'engagement — se gère côté engagement) : refus neutre 404.
    /// </summary>
    public PlanningResult Remove(AccessProfile actor, string missionId, string meetingId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!Authorize(actor, missionId, "MissionMeetingRemoveAttempt"))
            return PlanningResult.Forbidden();

        MeetingMissionId misId;
        MeetingId meetId;
        try { misId = MeetingMissionId.Of(missionId); meetId = MeetingId.Of(meetingId); }
        catch (PlanningValidationException ex) { return PlanningResult.Invalid(ex.Field, ex.Message); }

        try
        {
            if (!_meetings.TryGet(meetId, out var meeting) || meeting.MissionId is null || meeting.MissionId != misId)
                return PlanningResult.NotFound();
            _meetings.Remove(meetId);
        }
        catch (MeetingStoreUnavailableException) { return PlanningResult.Unavailable(); }

        _refSink.Unregister(misId.Value, meetId.Value);
        AuditOk(actor, misId.Value, "MissionMeetingRemoved", meetId.Value);
        return PlanningResult.Ok();
    }

    // --- Helpers ---

    private static MissionMeetingItem ToItem(Meeting m) => new(
        m.Id.Value, m.Title, m.Slot.Start, m.Slot.End, m.EngagementId?.Value, m.EngagementId is null);

    private bool Authorize(AccessProfile actor, string missionId, string attemptEvent)
    {
        if (EngagementCommandPolicy.CanManageMeetings(actor.Role))
            return true;
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, attemptEvent, missionId, "Denied", "SecurityEvent:UnauthorizedMeetingOp"));
        return false;
    }

    private void AuditOk(AccessProfile actor, string missionId, string evt, string meetingId) =>
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, evt, missionId, "Recorded", $"meeting={meetingId}"));
}

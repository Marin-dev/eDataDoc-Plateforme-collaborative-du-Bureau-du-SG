using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Domain;
using EDataDoc.Modules.Audit.Tests.Fakes;
using Xunit;

namespace EDataDoc.Modules.Audit.Tests.Application;

/// <summary>L2 — écriture idempotente et horodatage serveur (US-004).</summary>
public sealed class AuditEventRecorderTests
{
    private static readonly DateTimeOffset ServerNow = DateTimeOffset.Parse("2026-07-02T12:00:00Z");

    private static RecordAuditEventCommand ApprovalCommand(string key, DateTimeOffset? clientTime = null) => new()
    {
        IdempotencyKey = key,
        EventType = AuditEventType.ApprovalGranted,
        Actor = ActorRef.FromTrustedContext("prof-002", "P02", "Bureau du SG"),
        Target = AuditTargetRef.Create("FinalDocument", "FD-9", "v2"),
        OccurredAt = clientTime,
        Summary = "Approbation v2",
    };

    [Fact]
    public async Task Record_writes_entry_with_server_recorded_timestamp_SEC_REQ_17()
    {
        var store = new InMemoryAuditTrailStore();
        var recorder = new AuditEventRecorder(store, new FixedServerClock(ServerNow));

        var result = await recorder.RecordAsync(ApprovalCommand("approval-FD-9-v2"));

        Assert.Equal(AuditAppendResult.Appended, result);
        var entry = Assert.Single(store.Events);
        Assert.Equal(ServerNow, entry.RecordedAt); // horodatage imposé par le serveur
        Assert.Equal("prof-002", entry.Actor.ActorId);
        Assert.Equal("v2", entry.Target.Version);
    }

    [Fact]
    public async Task Record_is_idempotent_on_replay_exactly_once_RT_03()
    {
        var store = new InMemoryAuditTrailStore();
        var recorder = new AuditEventRecorder(store, new FixedServerClock(ServerNow));

        var first = await recorder.RecordAsync(ApprovalCommand("approval-FD-9-v2"));
        var replay = await recorder.RecordAsync(ApprovalCommand("approval-FD-9-v2"));

        Assert.Equal(AuditAppendResult.Appended, first);
        Assert.Equal(AuditAppendResult.AlreadyRecorded, replay);
        Assert.Single(store.Events); // l'événement figure exactement une fois
    }

    [Fact]
    public async Task Publish_then_unpublish_produce_two_distinct_entries()
    {
        var store = new InMemoryAuditTrailStore();
        var recorder = new AuditEventRecorder(store, new FixedServerClock(ServerNow));

        await recorder.RecordAsync(new RecordAuditEventCommand
        {
            IdempotencyKey = "report-R-1-published",
            EventType = AuditEventType.MissionReportPublished,
            Actor = ActorRef.FromTrustedContext("prof-007", "P07"),
            Target = AuditTargetRef.Create("MissionReport", "R-1"),
        });
        await recorder.RecordAsync(new RecordAuditEventCommand
        {
            IdempotencyKey = "report-R-1-unpublished",
            EventType = AuditEventType.MissionReportUnpublished,
            Actor = ActorRef.FromTrustedContext("prof-007", "P07"),
            Target = AuditTargetRef.Create("MissionReport", "R-1"),
        });

        Assert.Equal(2, store.Events.Count);
        Assert.Contains(store.Events, e => e.EventType == AuditEventType.MissionReportPublished);
        Assert.Contains(store.Events, e => e.EventType == AuditEventType.MissionReportUnpublished);
    }

    [Fact]
    public async Task Record_ignores_arbitrary_client_timestamp_for_recorded_at_AB_09()
    {
        var store = new InMemoryAuditTrailStore();
        var recorder = new AuditEventRecorder(store, new FixedServerClock(ServerNow));

        // Un producteur transmet un horodatage « métier » ; l'horodatage d'écriture reste serveur.
        var bogusClientTime = DateTimeOffset.Parse("1999-01-01T00:00:00Z");
        await recorder.RecordAsync(ApprovalCommand("approval-FD-9-v2", clientTime: bogusClientTime));

        var entry = Assert.Single(store.Events);
        Assert.Equal(ServerNow, entry.RecordedAt); // jamais l'heure fournie
    }
}

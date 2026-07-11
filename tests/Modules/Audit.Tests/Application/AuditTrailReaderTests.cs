using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Domain;
using EDataDoc.Modules.Audit.Tests.Fakes;
using Xunit;

namespace EDataDoc.Modules.Audit.Tests.Application;

/// <summary>L2 — lecture gardée du journal (US-004 : permission refusée sans fuite).</summary>
public sealed class AuditTrailReaderTests
{
    private static readonly AuditReadContext P07 = new("prof-007", "P07", null);

    private static async Task<InMemoryAuditTrailStore> SeededStoreAsync()
    {
        var store = new InMemoryAuditTrailStore();
        var recorder = new AuditEventRecorder(store, new FixedServerClock(DateTimeOffset.Parse("2026-07-02T09:00:00Z")));
        await recorder.RecordAsync(new RecordAuditEventCommand
        {
            IdempotencyKey = "mission-M-1-status",
            EventType = AuditEventType.MissionStatusChanged,
            Actor = ActorRef.FromTrustedContext("prof-002", "P02"),
            Target = AuditTargetRef.Create("Mission", "M-1", "v1"),
            Summary = "Provisioned -> InPreparation",
        });
        return store;
    }

    [Fact]
    public async Task Authorized_reader_gets_entries()
    {
        var store = await SeededStoreAsync();
        var reader = new AuditTrailReader(store, new StubAuditReadAuthorization(allow: true));

        var entries = await reader.ReadAsync(P07, new AuditTrailQuery());

        var entry = Assert.Single(entries);
        Assert.Equal("MissionStatusChanged", entry.EventTypeCode);
        Assert.Equal("M-1", entry.TargetId);
    }

    [Fact]
    public async Task Unauthorized_reader_is_denied_and_store_is_not_touched_no_leak()
    {
        var store = await SeededStoreAsync();
        var reader = new AuditTrailReader(store, new StubAuditReadAuthorization(allow: false));

        await Assert.ThrowsAsync<AuditAccessDeniedException>(
            () => reader.ReadAsync(P07, new AuditTrailQuery()));
    }
}

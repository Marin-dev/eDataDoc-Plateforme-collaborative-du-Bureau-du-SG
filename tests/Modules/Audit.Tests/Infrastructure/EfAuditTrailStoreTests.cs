using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Domain;
using EDataDoc.Modules.Audit.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EDataDoc.Modules.Audit.Tests.Infrastructure;

/// <summary>
/// L2/L3 — persistance append-only. Utilise SQLite relationnel en mémoire (connexion ouverte)
/// pour exercer réellement l'index unique d'idempotence et la garde SaveChanges, sans Azure SQL.
/// </summary>
public sealed class EfAuditTrailStoreTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AuditDbContext> _options;

    public EfAuditTrailStoreTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var ctx = new AuditDbContext(_options);
        ctx.Database.EnsureCreated();
    }

    private AuditDbContext NewContext() => new(_options);

    private static AuditEvent NewEvent(string idempotencyKey, string targetId = "M-1") => AuditEvent.Create(
        Guid.NewGuid(), idempotencyKey, AuditEventType.MissionStatusChanged,
        ActorRef.FromTrustedContext("prof-002", "P02"),
        AuditTargetRef.Create("Mission", targetId, "v1"),
        DateTimeOffset.Parse("2026-07-02T08:00:00Z"),
        DateTimeOffset.Parse("2026-07-02T08:00:01Z"),
        "Provisioned -> InPreparation");

    [Fact]
    public async Task Append_then_query_returns_entry()
    {
        await using (var write = NewContext())
        {
            var store = new EfAuditTrailStore(write);
            var result = await store.AppendAsync(NewEvent("mission-M-1-status"), CancellationToken.None);
            Assert.Equal(AuditAppendResult.Appended, result);
        }

        await using var read = NewContext();
        var reader = new EfAuditTrailStore(read);
        var entries = await reader.QueryAsync(new AuditTrailQuery { MissionId = "M-1" }, CancellationToken.None);

        var entry = Assert.Single(entries);
        Assert.Equal("M-1", entry.Target.TargetId);
    }

    [Fact]
    public async Task Query_returns_entries_most_recent_first_by_insertion_sequence()
    {
        // Trois écritures successives sur la même mission : la lecture doit rendre l'ordre
        // du ledger (dernier écrit en premier), garanti par la séquence d'insertion et non
        // par un ORDER BY DateTimeOffset (non traduisible par SQLite).
        await using (var write = NewContext())
        {
            var store = new EfAuditTrailStore(write);
            await store.AppendAsync(NewEvent("evt-1"), CancellationToken.None);
            await store.AppendAsync(NewEvent("evt-2"), CancellationToken.None);
            await store.AppendAsync(NewEvent("evt-3"), CancellationToken.None);
        }

        await using var read = NewContext();
        var entries = await new EfAuditTrailStore(read)
            .QueryAsync(new AuditTrailQuery { MissionId = "M-1" }, CancellationToken.None);

        Assert.Equal(
            new[] { "evt-3", "evt-2", "evt-1" },
            entries.Select(e => e.IdempotencyKey).ToArray());
    }

    [Fact]
    public async Task Duplicate_idempotency_key_is_absorbed_exactly_once_RT_03()
    {
        await using (var first = NewContext())
            await new EfAuditTrailStore(first).AppendAsync(NewEvent("mission-M-1-status"), CancellationToken.None);

        await using (var second = NewContext())
        {
            var result = await new EfAuditTrailStore(second).AppendAsync(NewEvent("mission-M-1-status"), CancellationToken.None);
            Assert.Equal(AuditAppendResult.AlreadyRecorded, result);
        }

        await using var read = NewContext();
        Assert.Equal(1, await read.AuditEvents.CountAsync());
    }

    [Fact]
    public async Task Modifying_an_existing_entry_is_rejected_append_only_SEC_REQ_15()
    {
        await using (var write = NewContext())
            await new EfAuditTrailStore(write).AppendAsync(NewEvent("mission-M-1-status"), CancellationToken.None);

        await using var ctx = NewContext();
        var record = await ctx.AuditEvents.FirstAsync();
        record.Summary = "TAMPERED";

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => ctx.SaveChangesAsync());
        Assert.Contains("append-only", ex.Message);
    }

    [Fact]
    public async Task Deleting_an_existing_entry_is_rejected_append_only_AB_11()
    {
        await using (var write = NewContext())
            await new EfAuditTrailStore(write).AppendAsync(NewEvent("mission-M-1-status"), CancellationToken.None);

        await using var ctx = NewContext();
        var record = await ctx.AuditEvents.FirstAsync();
        ctx.AuditEvents.Remove(record);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => ctx.SaveChangesAsync());
        Assert.Contains("append-only", ex.Message);

        await using var verify = NewContext();
        Assert.Equal(1, await verify.AuditEvents.CountAsync()); // l'entrée d'origine reste intacte
    }

    public void Dispose() => _connection.Dispose();
}

using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Domain;
using EDataDoc.Modules.Audit.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// US-053 (R-AUDIT-09) — Consultation du journal d'audit filtrable par VERSION figée exacte et par
/// ÉTAPE (code d'événement du catalogue fermé BC-10). Preuve L2 du store append-only : le filtrage est
/// appliqué À LA SOURCE (SQL), déterministe et cumulable, sans jamais muter le registre. On utilise
/// SQLite in-memory (déjà référencé par ce projet de tests) — même provider que la démo NonProduction.
/// </summary>
public sealed class Us053AuditFilterTests
{
    private static AuditDbContext NewContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new AuditDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static async Task SeedAsync(EfAuditTrailStore store, string eventType, string targetId, string? version, string idem)
    {
        var evt = AuditEvent.Create(
            Guid.NewGuid(),
            idem,
            AuditEventType.FromCode(eventType),
            ActorRef.FromTrustedContext("prof-002", "P02_SGM"),
            AuditTargetRef.Create("FinalDocument", targetId, version),
            new DateTimeOffset(2026, 7, 1, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 9, 0, 1, TimeSpan.Zero),
            "trace");
        await store.AppendAsync(evt, CancellationToken.None);
    }

    [Fact]
    public async Task Filters_by_version_and_by_stage_and_by_both()
    {
        // SQLite in-memory partagé : la connexion doit rester ouverte pour la durée du test.
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = NewContext(connection);
        var store = new EfAuditTrailStore(db);

        // Deux versions × deux étapes (types d'événement du catalogue fermé).
        await SeedAsync(store, "ApprovalRequested", "FD-1", "v1", "k1");
        await SeedAsync(store, "ApprovalGranted", "FD-1", "v1", "k2");
        await SeedAsync(store, "ApprovalRequested", "FD-1", "v2", "k3");
        await SeedAsync(store, "ApprovalGranted", "FD-1", "v2", "k4");

        // Sans filtre : les 4 entrées.
        var all = await store.QueryAsync(new AuditTrailQuery(), CancellationToken.None);
        Assert.Equal(4, all.Count);

        // Filtre VERSION seule : v1 → 2 entrées, toutes en v1.
        var v1 = await store.QueryAsync(new AuditTrailQuery { Version = "v1" }, CancellationToken.None);
        Assert.Equal(2, v1.Count);
        Assert.All(v1, e => Assert.Equal("v1", e.Target.Version));

        // Filtre ÉTAPE seule : ApprovalGranted → 2 entrées, toutes de cette étape.
        var granted = await store.QueryAsync(
            new AuditTrailQuery { EventTypeCode = "ApprovalGranted" }, CancellationToken.None);
        Assert.Equal(2, granted.Count);
        Assert.All(granted, e => Assert.Equal("ApprovalGranted", e.EventType.Code));

        // Filtres CUMULÉS version + étape : v2 + ApprovalGranted → exactement 1 entrée.
        var precise = await store.QueryAsync(
            new AuditTrailQuery { Version = "v2", EventTypeCode = "ApprovalGranted" }, CancellationToken.None);
        Assert.Single(precise);
        Assert.Equal("v2", precise[0].Target.Version);
        Assert.Equal("ApprovalGranted", precise[0].EventType.Code);

        // Filtre sans correspondance : version inconnue → aucune entrée (jamais une fuite d'autres versions).
        var none = await store.QueryAsync(new AuditTrailQuery { Version = "v99" }, CancellationToken.None);
        Assert.Empty(none);
    }
}

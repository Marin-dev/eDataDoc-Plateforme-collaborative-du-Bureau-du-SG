using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Domain;
using Microsoft.EntityFrameworkCore;

namespace EDataDoc.Modules.Audit.Infrastructure;

/// <summary>
/// Implémentation EF Core (Azure SQL) du store append-only. N'expose aucune écriture autre
/// que l'append idempotent (SEC-REQ-15). L'idempotence repose sur l'index unique de la clé
/// d'idempotence : en cas de rejeu concurrent, l'insertion en double est absorbée (RT-03).
/// </summary>
public sealed class EfAuditTrailStore : IAuditTrailStore
{
    private readonly AuditDbContext _db;

    public EfAuditTrailStore(AuditDbContext db) => _db = db ?? throw new ArgumentNullException(nameof(db));

    public async Task<AuditAppendResult> AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(auditEvent);

        // Court-circuit idempotent : événement déjà journalisé ?
        var alreadyExists = await _db.AuditEvents
            .AsNoTracking()
            .AnyAsync(e => e.IdempotencyKey == auditEvent.IdempotencyKey, cancellationToken);
        if (alreadyExists)
            return AuditAppendResult.AlreadyRecorded;

        _db.AuditEvents.Add(ToRecord(auditEvent));

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return AuditAppendResult.Appended;
        }
        catch (DbUpdateException)
        {
            // Rejeu concurrent possible : si l'index unique a bloqué le doublon, exactly-once
            // est préservé ; sinon l'échec est réel et remonte. (await interdit en filtre `when`.)
            if (await KeyExistsAsync(auditEvent.IdempotencyKey, cancellationToken))
                return AuditAppendResult.AlreadyRecorded;
            throw;
        }
    }

    public async Task<IReadOnlyList<AuditEvent>> QueryAsync(AuditTrailQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<AuditEventRecord> q = _db.AuditEvents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.MissionId))
            q = q.Where(e => e.TargetType == "Mission" && e.TargetId == query.MissionId);

        if (!string.IsNullOrWhiteSpace(query.TargetId))
            q = q.Where(e => e.TargetId == query.TargetId);

        // US-053 (R-AUDIT-09) : filtres de consultation par VERSION figée exacte et par ÉTAPE (code
        // d'événement du catalogue fermé). Appliqués À LA SOURCE (SQL), jamais post-filtrés côté client.
        if (!string.IsNullOrWhiteSpace(query.Version))
            q = q.Where(e => e.Version == query.Version);

        if (!string.IsNullOrWhiteSpace(query.EventTypeCode))
            q = q.Where(e => e.EventTypeCode == query.EventTypeCode);

        // Tri par séquence d'insertion décroissante : ordre chronologique réel du ledger
        // append-only, déterministe et sans ex æquo, traduisible côté serveur par SQL Server
        // comme par SQLite (un ORDER BY DateTimeOffset n'est pas traduisible par SQLite).
        var records = await q
            .OrderByDescending(e => e.Sequence)
            .Take(query.NormalizedMaxResults)
            .ToListAsync(cancellationToken);

        return records.Select(ToDomain).ToList();
    }

    private Task<bool> KeyExistsAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        _db.AuditEvents.AsNoTracking().AnyAsync(e => e.IdempotencyKey == idempotencyKey, cancellationToken);

    private static AuditEventRecord ToRecord(AuditEvent e) => new()
    {
        EventId = e.EventId,
        IdempotencyKey = e.IdempotencyKey,
        EventTypeCode = e.EventType.Code,
        ActorId = e.Actor.ActorId,
        ActorRole = e.Actor.Role,
        ActorDisplayName = e.Actor.DisplayName,
        TargetType = e.Target.TargetType,
        TargetId = e.Target.TargetId,
        Version = e.Target.Version,
        OccurredAt = e.OccurredAt,
        RecordedAt = e.RecordedAt,
        Summary = e.Summary,
    };

    private static AuditEvent ToDomain(AuditEventRecord r) => AuditEvent.Rehydrate(
        r.EventId,
        r.IdempotencyKey,
        AuditEventType.FromCode(r.EventTypeCode),
        ActorRef.Rehydrate(r.ActorId, r.ActorRole, r.ActorDisplayName),
        AuditTargetRef.Rehydrate(r.TargetType, r.TargetId, r.Version),
        r.OccurredAt,
        r.RecordedAt,
        r.Summary);
}

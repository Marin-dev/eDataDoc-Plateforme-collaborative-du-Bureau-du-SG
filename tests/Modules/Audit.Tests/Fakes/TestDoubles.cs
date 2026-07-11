using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Domain;

namespace EDataDoc.Modules.Audit.Tests.Fakes;

/// <summary>Horloge serveur figée (SEC-REQ-17) pour tests déterministes.</summary>
public sealed class FixedServerClock : IServerClock
{
    public FixedServerClock(DateTimeOffset now) => UtcNow = now;
    public DateTimeOffset UtcNow { get; }
}

/// <summary>Store en mémoire idempotent (clé d'idempotence), sans mutation/suppression.</summary>
public sealed class InMemoryAuditTrailStore : IAuditTrailStore
{
    private readonly List<AuditEvent> _events = new();
    public IReadOnlyList<AuditEvent> Events => _events;

    public Task<AuditAppendResult> AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        if (_events.Any(e => e.IdempotencyKey == auditEvent.IdempotencyKey))
            return Task.FromResult(AuditAppendResult.AlreadyRecorded);

        _events.Add(auditEvent);
        return Task.FromResult(AuditAppendResult.Appended);
    }

    public Task<IReadOnlyList<AuditEvent>> QueryAsync(AuditTrailQuery query, CancellationToken cancellationToken)
    {
        IEnumerable<AuditEvent> q = _events;
        if (!string.IsNullOrWhiteSpace(query.MissionId))
            q = q.Where(e => e.Target is { TargetType: "Mission" } && e.Target.TargetId == query.MissionId);
        if (!string.IsNullOrWhiteSpace(query.TargetId))
            q = q.Where(e => e.Target.TargetId == query.TargetId);

        return Task.FromResult<IReadOnlyList<AuditEvent>>(
            q.OrderByDescending(e => e.RecordedAt).Take(query.NormalizedMaxResults).ToList());
    }
}

/// <summary>Garde d'accès simulée (BC-08 / US-003) : autorise ou refuse selon un verdict fixe.</summary>
public sealed class StubAuditReadAuthorization : IAuditReadAuthorization
{
    private readonly bool _allow;
    public StubAuditReadAuthorization(bool allow) => _allow = allow;

    public Task<bool> CanReadAuditTrailAsync(AuditReadContext context, CancellationToken cancellationToken) =>
        Task.FromResult(_allow);
}

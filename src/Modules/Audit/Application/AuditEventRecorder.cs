using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Domain;

namespace EDataDoc.Modules.Audit.Application;

/// <summary>
/// Service applicatif d'écriture du journal (côté consommateur de l'outbox).
///
/// Garanties (US-004) :
/// <list type="bullet">
///   <item>Horodatage **serveur** imposé (SEC-REQ-17) : <see cref="AuditEvent.RecordedAt"/> vient
///     toujours de <see cref="IServerClock"/>. Un éventuel horodatage client serait ignoré (AB-09).</item>
///   <item>Idempotence / exactly-once (R-AUD-01, RT-03) : délégué au store via la clé d'idempotence.</item>
/// </list>
/// </summary>
public sealed class AuditEventRecorder
{
    private readonly IAuditTrailStore _store;
    private readonly IServerClock _clock;

    public AuditEventRecorder(IAuditTrailStore store, IServerClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Journalise un événement significatif de manière idempotente.</summary>
    public async Task<AuditAppendResult> RecordAsync(RecordAuditEventCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var recordedAt = _clock.UtcNow;                 // horodatage serveur d'écriture (SEC-REQ-17)
        var occurredAt = command.OccurredAt ?? recordedAt; // fourni par producteur interne de confiance sinon serveur

        var auditEvent = AuditEvent.Create(
            eventId: Guid.NewGuid(),
            idempotencyKey: command.IdempotencyKey,
            eventType: command.EventType,
            actor: command.Actor,
            target: command.Target,
            occurredAt: occurredAt,
            recordedAt: recordedAt,
            summary: command.Summary);

        return await _store.AppendAsync(auditEvent, cancellationToken);
    }
}

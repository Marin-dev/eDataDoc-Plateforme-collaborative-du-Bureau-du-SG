using EDataDoc.Modules.Audit.Domain;

namespace EDataDoc.Modules.Audit.Application;

/// <summary>
/// Projection de lecture d'une entrée d'audit (métadonnées non sensibles uniquement, SEC-REQ-18).
/// Consommée par le composant <c>AuditTrail</c> (lecture seule).
/// </summary>
public sealed record AuditEventView(
    Guid EventId,
    string EventTypeCode,
    string ActorId,
    string ActorRole,
    string? ActorDisplayName,
    string TargetType,
    string TargetId,
    string? Version,
    DateTimeOffset OccurredAt,
    DateTimeOffset RecordedAt,
    string Summary)
{
    public static AuditEventView From(AuditEvent e) => new(
        e.EventId,
        e.EventType.Code,
        e.Actor.ActorId,
        e.Actor.Role,
        e.Actor.DisplayName,
        e.Target.TargetType,
        e.Target.TargetId,
        e.Target.Version,
        e.OccurredAt,
        e.RecordedAt,
        e.Summary);
}

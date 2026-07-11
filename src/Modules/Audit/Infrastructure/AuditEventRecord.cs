namespace EDataDoc.Modules.Audit.Infrastructure;

/// <summary>
/// Modèle de persistance (EF Core) d'une entrée d'audit. Séparé du domaine pour garder le
/// domaine libre de toute dépendance d'infrastructure (invariant d'architecture : le domaine
/// ne connaît pas EF Core). Traduit vers/depuis <see cref="Domain.AuditEvent"/>.
/// </summary>
public sealed class AuditEventRecord
{
    /// <summary>
    /// Numéro de séquence d'insertion, généré par le store (identité). Clé de surrogate du
    /// ledger append-only : il matérialise l'ordre d'écriture réel du journal et sert de clé de
    /// tri déterministe (monotone, sans ex æquo), indépendante du fuseau/précision d'un
    /// <see cref="DateTimeOffset"/>. Portable : IDENTITY sous SQL Server, rowid sous SQLite.
    /// </summary>
    public long Sequence { get; set; }

    public Guid EventId { get; set; }
    public string IdempotencyKey { get; set; } = default!;
    public string EventTypeCode { get; set; } = default!;
    public string ActorId { get; set; } = default!;
    public string ActorRole { get; set; } = default!;
    public string? ActorDisplayName { get; set; }
    public string TargetType { get; set; } = default!;
    public string TargetId { get; set; } = default!;
    public string? Version { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public string Summary { get; set; } = default!;
}

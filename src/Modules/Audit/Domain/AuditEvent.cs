namespace EDataDoc.Modules.Audit.Domain;

/// <summary>
/// Entrée immuable du journal d'audit (Aggregate « Audit Trail »).
///
/// Invariants portés (US-004) :
/// <list type="bullet">
///   <item>R-AUD-01 : une entrée par événement significatif, append-only.</item>
///   <item>SEC-REQ-15 : immuable — aucune API de modification/suppression n'est exposée
///     (propriétés en lecture seule, aucun setter).</item>
///   <item>SEC-REQ-17 / AB-09 : <see cref="OccurredAt"/> et <see cref="RecordedAt"/> sont des
///     horodatages **serveur de confiance**, fournis à la construction par une source serveur ;
///     aucune valeur d'horodatage/d'acteur du client n'est acceptée.</item>
///   <item>SEC-REQ-18 : seules des métadonnées/références non sensibles sont stockées
///     (<see cref="Summary"/> borné, pas de contenu documentaire ni de secret).</item>
/// </list>
///
/// L'idempotence (exactly-once, RT-03) repose sur <see cref="IdempotencyKey"/> : un même
/// événement significatif rejoué produit la même clé et n'est appendé qu'une fois.
/// </summary>
public sealed class AuditEvent
{
    /// <summary>Longueur maximale du résumé — garde-fou anti-fuite (SEC-REQ-18).</summary>
    public const int MaxSummaryLength = 512;

    public Guid EventId { get; }

    /// <summary>Clé déterministe d'idempotence de l'événement source (exactly-once).</summary>
    public string IdempotencyKey { get; }

    public AuditEventType EventType { get; }

    public ActorRef Actor { get; }

    public AuditTargetRef Target { get; }

    /// <summary>Instant de l'événement métier, horodaté par le serveur (SEC-REQ-17).</summary>
    public DateTimeOffset OccurredAt { get; }

    /// <summary>Instant d'écriture au journal, horodaté par le serveur (SEC-REQ-17).</summary>
    public DateTimeOffset RecordedAt { get; }

    /// <summary>Résumé court, métadonnées uniquement (SEC-REQ-18). Peut être vide.</summary>
    public string Summary { get; }

    private AuditEvent(
        Guid eventId,
        string idempotencyKey,
        AuditEventType eventType,
        ActorRef actor,
        AuditTargetRef target,
        DateTimeOffset occurredAt,
        DateTimeOffset recordedAt,
        string summary)
    {
        EventId = eventId;
        IdempotencyKey = idempotencyKey;
        EventType = eventType;
        Actor = actor;
        Target = target;
        OccurredAt = occurredAt;
        RecordedAt = recordedAt;
        Summary = summary;
    }

    /// <summary>
    /// Crée une nouvelle entrée d'audit. Les horodatages proviennent **du serveur** (les
    /// paramètres <paramref name="occurredAt"/> / <paramref name="recordedAt"/> sont produits
    /// par <c>IServerClock</c> côté application, jamais par le client — AB-09).
    /// </summary>
    public static AuditEvent Create(
        Guid eventId,
        string idempotencyKey,
        AuditEventType eventType,
        ActorRef actor,
        AuditTargetRef target,
        DateTimeOffset occurredAt,
        DateTimeOffset recordedAt,
        string? summary)
    {
        if (eventId == Guid.Empty)
            throw new AuditValidationException("L'identifiant de l'entrée d'audit est obligatoire.");
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new AuditValidationException("La clé d'idempotence de l'événement est obligatoire (exactly-once).");
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(target);

        var safeSummary = (summary ?? string.Empty).Trim();
        if (safeSummary.Length > MaxSummaryLength)
            throw new AuditValidationException(
                $"Le résumé d'audit dépasse {MaxSummaryLength} caractères : seules des métadonnées non sensibles sont autorisées (SEC-REQ-18).");

        return new AuditEvent(eventId, idempotencyKey.Trim(), eventType, actor, target, occurredAt, recordedAt, safeSummary);
    }

    /// <summary>Reconstruction en lecture depuis la persistance (jamais de mutation).</summary>
    public static AuditEvent Rehydrate(
        Guid eventId,
        string idempotencyKey,
        AuditEventType eventType,
        ActorRef actor,
        AuditTargetRef target,
        DateTimeOffset occurredAt,
        DateTimeOffset recordedAt,
        string summary) =>
        new(eventId, idempotencyKey, eventType, actor, target, occurredAt, recordedAt, summary);
}

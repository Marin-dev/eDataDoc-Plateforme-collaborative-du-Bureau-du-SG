using EDataDoc.Modules.Audit.Domain;

namespace EDataDoc.Modules.Audit.Application;

/// <summary>
/// Commande interne d'écriture d'un événement significatif au journal.
///
/// Émise **par des producteurs internes de confiance** (consommateurs d'événements de domaine
/// via l'outbox), jamais directement par un client HTTP. Les valeurs sensibles pour la
/// non-répudiation — identité de l'acteur et horodatage — ne sont **pas** prises d'un client :
/// <list type="bullet">
///   <item><see cref="Actor"/> est résolu côté serveur (SEC-REQ-17 / AB-09).</item>
///   <item>l'horodatage d'écriture est imposé par <c>IServerClock</c> dans le recorder.</item>
/// </list>
///
/// <see cref="IdempotencyKey"/> rend l'écriture exactly-once en cas de rejeu (outbox, RT-03).
/// </summary>
public sealed record RecordAuditEventCommand
{
    public required string IdempotencyKey { get; init; }

    public required AuditEventType EventType { get; init; }

    public required ActorRef Actor { get; init; }

    public required AuditTargetRef Target { get; init; }

    /// <summary>
    /// Instant métier de l'événement, fourni par le producteur interne de confiance
    /// (ex. horodatage de l'événement de domaine côté serveur). Optionnel : à défaut,
    /// le recorder utilise l'horloge serveur. Jamais une valeur client (AB-09).
    /// </summary>
    public DateTimeOffset? OccurredAt { get; init; }

    /// <summary>Résumé court, métadonnées uniquement (SEC-REQ-18).</summary>
    public string? Summary { get; init; }
}

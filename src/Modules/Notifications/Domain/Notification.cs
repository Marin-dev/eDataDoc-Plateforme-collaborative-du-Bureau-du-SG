namespace EDataDoc.Modules.Notifications.Domain;

/// <summary>
/// Aggregate Root `Notification` (domain-model.md §BC-09).
///
/// Invariants portés (US-005 / US-037) :
/// <list type="bullet">
///   <item><b>R-NOT-01 (minimum de données sensibles)</b> : structurellement garanti — la notification
///     ne possède AUCUN champ de contenu libre. Elle ne porte qu'un <see cref="Type"/> canonique,
///     une <see cref="Mission"/> (référence autorisée) et une <see cref="Target"/> (métadonnées de
///     cloisonnement). Impossible d'y stocker un extrait C2/C3 ni un lien externe.</item>
///   <item><b>Anti shadow IT (SEC-REQ-25)</b> : aucun champ URL/e-mail — la notification n'invite
///     jamais à sortir de l'outil (DEC-0015 : plateforme uniquement au MVP).</item>
///   <item><b>Exactly-once</b> : <see cref="IdempotencyKey"/> déterministe de l'événement source ;
///     un même événement rejoué (redelivery outbox / BC-03) ne crée pas de doublon.</item>
///   <item><b>Horodatages serveur</b> : <see cref="OccurredAt"/> / <see cref="CreatedAt"/> sont
///     fournis par une horloge serveur de confiance (jamais par le client).</item>
/// </list>
///
/// L'audience est déterminée par <see cref="RecipientProfileId"/> (destinataire personnel explicite,
/// ex. « décision me concernant ») OU, s'il est <c>null</c>, par la portée de <see cref="Target"/>
/// (Department propriétaire), évaluée à la lecture contre le PermissionScope du lecteur.
/// </summary>
public sealed class Notification
{
    public Guid NotificationId { get; }

    /// <summary>Clé déterministe d'idempotence de l'événement source (exactly-once).</summary>
    public string IdempotencyKey { get; }

    public NotificationType Type { get; }

    public MissionReference Mission { get; }

    public NotificationTarget Target { get; }

    /// <summary>Destinataire personnel explicite, ou <c>null</c> pour une audience de portée (Department).</summary>
    public string? RecipientProfileId { get; }

    /// <summary>Instant de l'événement métier, horodaté serveur.</summary>
    public DateTimeOffset OccurredAt { get; }

    /// <summary>Instant de création de la notification, horodaté serveur.</summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>Instant de lecture (accusé « marquer lu »), ou <c>null</c> si non lue.</summary>
    public DateTimeOffset? ReadAt { get; private set; }

    public bool IsRead => ReadAt.HasValue;

    private Notification(
        Guid notificationId,
        string idempotencyKey,
        NotificationType type,
        MissionReference mission,
        NotificationTarget target,
        string? recipientProfileId,
        DateTimeOffset occurredAt,
        DateTimeOffset createdAt,
        DateTimeOffset? readAt)
    {
        NotificationId = notificationId;
        IdempotencyKey = idempotencyKey;
        Type = type;
        Mission = mission;
        Target = target;
        RecipientProfileId = recipientProfileId;
        OccurredAt = occurredAt;
        CreatedAt = createdAt;
        ReadAt = readAt;
    }

    /// <summary>
    /// Crée une notification. Les horodatages proviennent du serveur (fournis par l'application via
    /// l'horloge serveur). Le contenu affiché dérive du seul <paramref name="type"/> (R-NOT-01).
    /// </summary>
    public static Notification Create(
        Guid notificationId,
        string idempotencyKey,
        NotificationType type,
        MissionReference mission,
        NotificationTarget target,
        string? recipientProfileId,
        DateTimeOffset occurredAt,
        DateTimeOffset createdAt)
    {
        if (notificationId == Guid.Empty)
            throw new NotificationValidationException("L'identifiant de la notification est obligatoire.");
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new NotificationValidationException("La clé d'idempotence de l'événement source est obligatoire (exactly-once).");
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(target);

        var recipient = string.IsNullOrWhiteSpace(recipientProfileId) ? null : recipientProfileId.Trim();

        return new Notification(
            notificationId, idempotencyKey.Trim(), type, mission, target, recipient, occurredAt, createdAt, readAt: null);
    }

    /// <summary>Reconstruction depuis la persistance (aucune règle rejouée).</summary>
    public static Notification Rehydrate(
        Guid notificationId,
        string idempotencyKey,
        NotificationType type,
        MissionReference mission,
        NotificationTarget target,
        string? recipientProfileId,
        DateTimeOffset occurredAt,
        DateTimeOffset createdAt,
        DateTimeOffset? readAt) =>
        new(notificationId, idempotencyKey, type, mission, target, recipientProfileId, occurredAt, createdAt, readAt);

    /// <summary>
    /// Marque la notification comme lue. Idempotent : conserve le premier accusé de lecture
    /// (relire ne réécrit pas l'horodatage). L'horodatage vient du serveur.
    /// </summary>
    public void MarkRead(DateTimeOffset readAt)
    {
        ReadAt ??= readAt;
    }
}

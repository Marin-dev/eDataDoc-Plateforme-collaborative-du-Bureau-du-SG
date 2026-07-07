using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Application.Ports;

/// <summary>
/// Port de persistance des notifications. L'écriture est idempotente (exactly-once sur la clé
/// d'idempotence de l'événement source). La lecture renvoie un ensemble CANDIDAT : l'autorisation
/// de distribution (PermissionScope) est appliquée EN AMONT par la couche application — ce port
/// suppose que le filtrage par droits sera fait par l'appelant (jamais renvoyé brut au client).
/// </summary>
public interface INotificationStore
{
    /// <summary>
    /// Ajoute une notification si sa clé d'idempotence est inédite ; sinon ne fait rien
    /// (exactly-once). Absorbe les rejeux d'événements (redelivery outbox / BC-03).
    /// </summary>
    Task<NotificationAppendResult> AppendAsync(Notification notification, CancellationToken cancellationToken);

    /// <summary>Lit les notifications candidates (bornées), à filtrer par droits par l'appelant.</summary>
    Task<IReadOnlyList<Notification>> QueryAsync(NotificationQuery query, CancellationToken cancellationToken);

    /// <summary>Retrouve une notification par identifiant, ou <c>null</c> si absente.</summary>
    Task<Notification?> FindAsync(Guid notificationId, CancellationToken cancellationToken);

    /// <summary>Enregistre l'accusé de lecture (idempotent côté agrégat). L'autorisation est vérifiée en amont.</summary>
    Task MarkReadAsync(Guid notificationId, DateTimeOffset readAt, CancellationToken cancellationToken);
}

/// <summary>Résultat d'un append idempotent.</summary>
public enum NotificationAppendResult
{
    /// <summary>Nouvelle notification écrite.</summary>
    Appended = 0,

    /// <summary>Événement déjà notifié (clé d'idempotence connue) — aucun doublon créé.</summary>
    AlreadyNotified = 1,
}

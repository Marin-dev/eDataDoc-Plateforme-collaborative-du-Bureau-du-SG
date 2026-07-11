using Edatadoc.Access.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// Service applicatif d'ÉMISSION d'une notification (côté consommateur d'événements internes).
///
/// Garanties (US-005 / US-037) :
/// <list type="bullet">
///   <item>Horodatage <b>serveur</b> imposé : <see cref="Notification.CreatedAt"/> vient toujours de
///     <see cref="IClock"/> (primitive partagée BC-08) ; un horodatage client serait ignoré.</item>
///   <item>Exactly-once : idempotence déléguée au store via la clé d'idempotence (anti-doublon au
///     rejeu d'un événement BC-03 / outbox).</item>
///   <item>Contenu système : le type est validé contre le catalogue fermé ; aucune donnée sensible
///     n'est stockée (R-NOT-01 garanti par l'absence de champ de contenu).</item>
/// </list>
/// </summary>
public sealed class NotificationEmitter
{
    private readonly INotificationStore _store;
    private readonly IClock _clock;

    public NotificationEmitter(INotificationStore store, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Émet une notification de manière idempotente.</summary>
    public async Task<NotificationAppendResult> EmitAsync(EmitNotificationCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var createdAt = _clock.UtcNow;                     // horodatage serveur de création
        var occurredAt = command.OccurredAt ?? createdAt;  // producteur interne de confiance sinon serveur

        var notification = Notification.Create(
            notificationId: Guid.NewGuid(),
            idempotencyKey: command.IdempotencyKey,
            type: NotificationType.FromCode(command.TypeCode),
            mission: MissionReference.Create(command.MissionId, command.MissionLabel),
            target: NotificationTarget.Create(command.BoundedContext, command.OwnerDepartment, command.Confidentiality),
            recipientProfileId: command.RecipientProfileId,
            occurredAt: occurredAt,
            createdAt: createdAt);

        return await _store.AppendAsync(notification, cancellationToken);
    }
}

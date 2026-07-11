using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Notifications.Application.Ports;

namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// Service applicatif « marquer lu / ouvrir » (action qui reste DANS la plateforme — SEC-REQ-25).
///
/// Anti-IDOR (US-005 / US-037) : valide l'appartenance de la notification au lecteur AVANT toute
/// mutation. Un lecteur ne peut ni marquer lue ni ouvrir une notification qui ne lui est pas
/// destinée ; le refus est NEUTRE (<see cref="NotificationAccessDeniedException"/> → 404 indistinct),
/// sans révéler l'existence d'une notification d'une autre Department.
/// </summary>
public sealed class MarkNotificationReadService
{
    private readonly INotificationStore _store;
    private readonly INotificationReadPolicy _policy;
    private readonly IClock _clock;

    public MarkNotificationReadService(INotificationStore store, INotificationReadPolicy policy, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task MarkAsReadAsync(AccessProfile reader, Guid notificationId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var notification = await _store.FindAsync(notificationId, cancellationToken);

        // Absente OU hors périmètre → même refus neutre (non-divulgation, anti-IDOR).
        if (notification is null || !_policy.CanDeliver(reader, notification))
            throw new NotificationAccessDeniedException();

        await _store.MarkReadAsync(notificationId, _clock.UtcNow, cancellationToken);
    }
}

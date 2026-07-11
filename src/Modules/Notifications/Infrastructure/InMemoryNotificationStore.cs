using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Infrastructure;

/// <summary>
/// Adaptateur en mémoire du store de notifications (MVP / support de test), à l'image de BC-08.
/// L'adaptateur EF Core (schéma <c>notifications</c>) le remplacera sans toucher au domaine
/// (ports inchangés). Idempotence par clé, exactly-once ; accès protégé par un verrou simple.
/// </summary>
public sealed class InMemoryNotificationStore : INotificationStore
{
    private readonly object _lock = new();
    private readonly List<Notification> _items = new();
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    public Task<NotificationAppendResult> AppendAsync(Notification notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        lock (_lock)
        {
            if (!_keys.Add(notification.IdempotencyKey))
                return Task.FromResult(NotificationAppendResult.AlreadyNotified);

            _items.Add(notification);
            return Task.FromResult(NotificationAppendResult.Appended);
        }
    }

    public Task<IReadOnlyList<Notification>> QueryAsync(NotificationQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        lock (_lock)
        {
            IEnumerable<Notification> q = _items;

            if (!string.IsNullOrWhiteSpace(query.MissionId))
                q = q.Where(n => string.Equals(n.Mission.MissionId, query.MissionId, StringComparison.Ordinal));

            var list = q
                .OrderByDescending(n => n.CreatedAt)
                .Take(query.NormalizedMaxResults)
                .ToList();

            return Task.FromResult<IReadOnlyList<Notification>>(list);
        }
    }

    public Task<Notification?> FindAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var found = _items.FirstOrDefault(n => n.NotificationId == notificationId);
            return Task.FromResult<Notification?>(found);
        }
    }

    public Task MarkReadAsync(Guid notificationId, DateTimeOffset readAt, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _items.FirstOrDefault(n => n.NotificationId == notificationId)?.MarkRead(readAt);
            return Task.CompletedTask;
        }
    }
}

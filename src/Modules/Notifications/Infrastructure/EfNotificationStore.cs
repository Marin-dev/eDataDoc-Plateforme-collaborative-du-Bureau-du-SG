using Edatadoc.Access.Domain;
using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using EDataDoc.Modules.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace EDataDoc.Modules.Notifications.Infrastructure;

/// <summary>
/// Implémentation EF Core (Azure SQL) du store de notifications. L'idempotence repose sur l'index
/// unique de la clé : en cas de rejeu concurrent, l'insertion en double est absorbée (exactly-once).
/// </summary>
public sealed class EfNotificationStore : INotificationStore
{
    private readonly NotificationsDbContext _db;

    public EfNotificationStore(NotificationsDbContext db) => _db = db ?? throw new ArgumentNullException(nameof(db));

    public async Task<NotificationAppendResult> AppendAsync(Notification notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        var alreadyExists = await _db.Notifications
            .AsNoTracking()
            .AnyAsync(e => e.IdempotencyKey == notification.IdempotencyKey, cancellationToken);
        if (alreadyExists)
            return NotificationAppendResult.AlreadyNotified;

        _db.Notifications.Add(ToRecord(notification));

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return NotificationAppendResult.Appended;
        }
        catch (DbUpdateException)
        {
            // Rejeu concurrent : si l'index unique a bloqué le doublon, exactly-once est préservé.
            if (await _db.Notifications.AsNoTracking().AnyAsync(e => e.IdempotencyKey == notification.IdempotencyKey, cancellationToken))
                return NotificationAppendResult.AlreadyNotified;
            throw;
        }
    }

    public async Task<IReadOnlyList<Notification>> QueryAsync(NotificationQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<NotificationRecord> q = _db.Notifications.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.MissionId))
            q = q.Where(e => e.MissionId == query.MissionId);

        var records = await q
            .OrderByDescending(e => e.CreatedAt)
            .Take(query.NormalizedMaxResults)
            .ToListAsync(cancellationToken);

        return records.Select(ToDomain).ToList();
    }

    public async Task<Notification?> FindAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        var record = await _db.Notifications
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.NotificationId == notificationId, cancellationToken);

        return record is null ? null : ToDomain(record);
    }

    public async Task MarkReadAsync(Guid notificationId, DateTimeOffset readAt, CancellationToken cancellationToken)
    {
        var record = await _db.Notifications.FirstOrDefaultAsync(e => e.NotificationId == notificationId, cancellationToken);
        if (record is null)
            return;

        // Idempotent : conserve le premier accusé de lecture.
        record.ReadAt ??= readAt;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static NotificationRecord ToRecord(Notification n) => new()
    {
        NotificationId = n.NotificationId,
        IdempotencyKey = n.IdempotencyKey,
        TypeCode = n.Type.Code,
        MissionId = n.Mission.MissionId,
        MissionLabel = n.Mission.Label,
        BoundedContext = n.Target.BoundedContext,
        OwnerDepartment = n.Target.OwnerDepartment?.Code,
        Confidentiality = n.Target.Confidentiality,
        RecipientProfileId = n.RecipientProfileId,
        OccurredAt = n.OccurredAt,
        CreatedAt = n.CreatedAt,
        ReadAt = n.ReadAt,
    };

    private static Notification ToDomain(NotificationRecord r) => Notification.Rehydrate(
        r.NotificationId,
        r.IdempotencyKey,
        NotificationType.FromCode(r.TypeCode),
        MissionReference.Create(r.MissionId, r.MissionLabel),
        NotificationTarget.Create(
            r.BoundedContext,
            r.OwnerDepartment is null ? null : Department.Of(r.OwnerDepartment),
            r.Confidentiality),
        r.RecipientProfileId,
        r.OccurredAt,
        r.CreatedAt,
        r.ReadAt);
}

using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// Groupe de notifications d'une même mission (regroupement anti-surcharge RUX6). Le centre de
/// notifications renvoie une LISTE de ces groupes — jamais un flux plat illimité (US-005).
/// </summary>
public sealed record MissionNotificationGroupView(
    string MissionId,
    string MissionLabel,
    int UnreadCount,
    DateTimeOffset LatestAt,
    IReadOnlyList<NotificationView> Notifications)
{
    /// <summary>
    /// Construit un groupe à partir des notifications (déjà filtrées par droits) d'une mission.
    /// Les notifications sont ordonnées de la plus récente à la plus ancienne.
    /// </summary>
    public static MissionNotificationGroupView From(IEnumerable<Notification> missionNotifications)
    {
        var ordered = missionNotifications
            .OrderByDescending(n => n.CreatedAt)
            .ToList();

        if (ordered.Count == 0)
            throw new InvalidOperationException("Un groupe de mission requiert au moins une notification.");

        var first = ordered[0];
        var views = ordered.Select(NotificationView.From).ToList();
        var unread = ordered.Count(n => !n.IsRead);

        return new MissionNotificationGroupView(
            first.Mission.MissionId,
            first.Mission.Label,
            unread,
            first.CreatedAt,
            views);
    }
}

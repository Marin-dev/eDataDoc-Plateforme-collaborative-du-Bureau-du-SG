using Edatadoc.Access.Domain;
using EDataDoc.Modules.Notifications.Application.Ports;
using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// Service applicatif de LECTURE du centre de notifications (US-005 / US-037).
///
/// Applique le filtrage par droits <b>côté serveur</b> AVANT tout regroupement ou comptage
/// (<see cref="INotificationReadPolicy"/> fondé sur le PermissionScope réel du lecteur) : une
/// notification hors périmètre n'apparaît nulle part et n'incrémente aucun compteur (non-fuite,
/// abuse case). Les notifications autorisées sont ensuite <b>regroupées par mission</b> (RUX6)
/// pour limiter la surcharge — jamais un flux plat illimité.
/// </summary>
public sealed class NotificationCenterReader
{
    private readonly INotificationStore _store;
    private readonly INotificationReadPolicy _policy;

    public NotificationCenterReader(INotificationStore store, INotificationReadPolicy policy)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
    }

    /// <summary>Renvoie les notifications autorisées du lecteur, regroupées par mission (plus récentes d'abord).</summary>
    public async Task<IReadOnlyList<MissionNotificationGroupView>> ReadAsync(
        AccessProfile reader,
        NotificationQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(query);

        var candidates = await _store.QueryAsync(query, cancellationToken);

        // Filtrage par droits AVANT regroupement/comptage (non-fuite).
        var authorized = candidates.Where(n => _policy.CanDeliver(reader, n)).ToList();

        // Regroupement anti-surcharge par mission (RUX6), groupes du plus récent au plus ancien.
        return authorized
            .GroupBy(n => n.Mission.MissionId, StringComparer.Ordinal)
            .Select(MissionNotificationGroupView.From)
            .OrderByDescending(g => g.LatestAt)
            .ToList();
    }
}

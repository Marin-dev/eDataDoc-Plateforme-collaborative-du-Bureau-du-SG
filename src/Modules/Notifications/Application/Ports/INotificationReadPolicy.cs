using Edatadoc.Access.Domain;
using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Application.Ports;

/// <summary>
/// Règle de DISTRIBUTION serveur d'une notification (« qui la reçoit »). C'est la traduction, pour
/// BC-09, du filtrage par droits exigé par US-005 / US-037 : une notification n'est délivrée qu'aux
/// destinataires autorisés selon le <see cref="AccessProfile"/> du lecteur (PermissionScope +
/// habilitation de confidentialité). L'implémentation par défaut s'appuie sur les primitives réelles
/// de BC-08 (PermissionScope, ACL C3) — elle ne réécrit pas la garde d'accès.
///
/// Propriété de non-fuite : un lecteur hors périmètre ne reçoit RIEN et ne peut RIEN déduire — ni
/// via un libellé, ni via un compteur (le filtrage a lieu avant tout comptage/affichage).
/// </summary>
public interface INotificationReadPolicy
{
    /// <summary>Vrai si <paramref name="reader"/> est un destinataire autorisé de <paramref name="notification"/>.</summary>
    bool CanDeliver(AccessProfile reader, Notification notification);
}

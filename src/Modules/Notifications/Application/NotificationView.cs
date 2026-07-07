using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// DTO de lecture d'une notification. N'expose QUE des métadonnées (R-NOT-01) : type canonique,
/// référence de mission autorisée, horodatages serveur, état lu/non lu. AUCUN contenu documentaire,
/// AUCUN libellé sensible, AUCUN lien externe/e-mail (SEC-REQ-25 anti shadow IT). Le libellé FR
/// affiché est dérivé du <see cref="TypeCode"/> côté front (DEC-0021).
/// </summary>
public sealed record NotificationView(
    Guid NotificationId,
    string TypeCode,
    string MissionId,
    string MissionLabel,
    DateTimeOffset OccurredAt,
    DateTimeOffset CreatedAt,
    bool IsRead)
{
    public static NotificationView From(Notification n) => new(
        n.NotificationId,
        n.Type.Code,
        n.Mission.MissionId,
        n.Mission.Label,
        n.OccurredAt,
        n.CreatedAt,
        n.IsRead);
}

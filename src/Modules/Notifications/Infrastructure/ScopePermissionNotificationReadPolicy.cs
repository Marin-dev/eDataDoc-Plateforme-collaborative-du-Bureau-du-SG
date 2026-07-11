using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Notifications.Application.Ports;
using EDataDoc.Modules.Notifications.Domain;

namespace EDataDoc.Modules.Notifications.Infrastructure;

/// <summary>
/// Implémentation par défaut de la règle de distribution (US-005 / US-037), fondée sur les
/// primitives RÉELLES de BC-08 — <see cref="PermissionScope"/> et l'ACL de confidentialité
/// (<see cref="IConfidentialityPolicyStore"/>, SEC-REQ-32). BC-09 ne réécrit pas la garde : il
/// réutilise ses briques pour décider « qui reçoit ».
///
/// Ordre d'évaluation (refus par défaut) :
/// <list type="number">
///   <item>Destinataire personnel explicite : délivré uniquement au profil ciblé.</item>
///   <item>Audience de portée : le PermissionScope du lecteur doit couvrir la Department propriétaire
///     (mission-wide si <c>null</c>) — cloisonnement R-ACC-03, non-fuite inter-Department.</item>
///   <item>Confidentialité C3 : habilitation explicite requise (ACL, SEC-REQ-07) — défense en profondeur,
///     même si les notifications ne portent pas de contenu.</item>
/// </list>
/// </summary>
public sealed class ScopePermissionNotificationReadPolicy : INotificationReadPolicy
{
    private readonly IConfidentialityPolicyStore _confidentiality;

    public ScopePermissionNotificationReadPolicy(IConfidentialityPolicyStore confidentiality)
    {
        _confidentiality = confidentiality ?? throw new ArgumentNullException(nameof(confidentiality));
    }

    public bool CanDeliver(AccessProfile reader, Notification notification)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(notification);

        // 1. Destinataire personnel explicite (ex. « décision me concernant »).
        if (notification.RecipientProfileId is not null)
        {
            if (!string.Equals(notification.RecipientProfileId, reader.ProfileId, StringComparison.Ordinal))
                return false;
        }
        else
        {
            // 2. Audience de portée : le lecteur doit couvrir la Department propriétaire (cloisonnement).
            var owner = notification.Target.OwnerDepartment;
            if (owner is not null && !reader.Scope.Covers(owner))
                return false;
        }

        // 3. Confidentialité C3 : habilitation explicite requise (défense en profondeur).
        if (notification.Target.Confidentiality == ConfidentialityLevel.HighlyConfidential)
        {
            var department = notification.Target.OwnerDepartment ?? Department.Of("_global");
            if (!_confidentiality.IsEntitled(reader.Role, department, ConfidentialityLevel.HighlyConfidential))
                return false;
        }

        return true;
    }
}

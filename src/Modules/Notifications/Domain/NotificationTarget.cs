using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Notifications.Domain;

/// <summary>
/// Cible métier d'une notification, telle que vue par la règle de distribution serveur.
/// Ne porte AUCUN contenu (R-NOT-01) : uniquement les métadonnées nécessaires au filtrage par droits.
///
/// Réutilise les primitives partagées de BC-08 (<see cref="Department"/>, <see cref="ConfidentialityLevel"/>)
/// afin que le cloisonnement notifié soit cohérent avec la garde d'accès réelle (US-005 / US-037 :
/// filtrage serveur par PermissionScope), sans réécrire cette garde.
/// </summary>
/// <param name="BoundedContext">BC émetteur de l'événement (ex. "BC-03", "BC-05").</param>
/// <param name="OwnerDepartment">
/// Department concernée (cloisonnement R-ACC-03) ; <c>null</c> = notification de portée mission
/// (adressée à tout lecteur autorisé sur la mission, sans restriction de Department).
/// </param>
/// <param name="Confidentiality">Niveau de confidentialité de l'objet notifié (C3 → habilitation requise).</param>
public sealed record NotificationTarget(
    string BoundedContext,
    Department? OwnerDepartment,
    ConfidentialityLevel Confidentiality)
{
    public static NotificationTarget Create(
        string boundedContext,
        Department? ownerDepartment,
        ConfidentialityLevel confidentiality)
    {
        if (string.IsNullOrWhiteSpace(boundedContext))
            throw new NotificationValidationException("Le Bounded Context émetteur de la notification est obligatoire.");

        return new NotificationTarget(boundedContext.Trim(), ownerDepartment, confidentiality);
    }
}

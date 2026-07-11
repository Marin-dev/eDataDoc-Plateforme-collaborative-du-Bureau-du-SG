namespace EDataDoc.Modules.Notifications.Domain;

/// <summary>
/// Levée quand une notification viole un invariant d'entrée (type inconnu, référence de mission
/// vide, etc.). Le contenu généré par le système est validé avant écriture (US-037 : contenu de
/// libellé non issu d'entrée utilisateur brute).
/// </summary>
public sealed class NotificationValidationException : Exception
{
    public NotificationValidationException(string message) : base(message)
    {
    }
}

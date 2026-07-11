namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// Levée quand un lecteur tente une action (marquer lu / ouvrir) sur une notification qui ne lui est
/// pas destinée, OU sur une notification inexistante. Le message est NEUTRE : la couche HTTP la mappe
/// vers un 404 indistinct (anti-IDOR / non-divulgation) — « n'existe pas » ≡ « existe mais interdit »,
/// afin de ne pas révéler l'existence d'une notification d'une autre Department (US-005 / US-037).
/// </summary>
public sealed class NotificationAccessDeniedException : Exception
{
    public NotificationAccessDeniedException()
        : base("Notification introuvable ou hors de votre périmètre.")
    {
    }
}

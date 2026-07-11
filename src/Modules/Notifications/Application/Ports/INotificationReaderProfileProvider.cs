using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Notifications.Application.Ports;

/// <summary>
/// PORT (consumer-side) de résolution du profil d'accès du lecteur courant depuis la session
/// authentifiée. L'identité et la portée sont de confiance SERVEUR (jamais un champ fourni par le
/// client). L'adaptateur est fourni par la composition transverse (BC-08 : connexion simulée US-001
/// → <see cref="AccessProfile"/>). BC-09 dépend de ce port sans réécrire l'authentification.
/// </summary>
public interface INotificationReaderProfileProvider
{
    /// <summary>Profil du lecteur courant, ou <c>null</c> si non authentifié / profil inconnu.</summary>
    Task<AccessProfile?> GetCurrentAsync(CancellationToken cancellationToken);
}

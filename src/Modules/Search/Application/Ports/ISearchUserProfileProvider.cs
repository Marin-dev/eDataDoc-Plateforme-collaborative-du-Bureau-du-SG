using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Search.Application.Ports;

/// <summary>
/// PORT (consumer-side) de résolution du profil d'accès de l'utilisateur courant depuis la session
/// authentifiée. L'identité et la portée sont de confiance SERVEUR (jamais un champ fourni par le
/// client — le client ne peut donc pas élargir son périmètre, SEC-REQ-05). L'adaptateur est fourni par
/// la composition transverse (BC-08 : connexion simulée US-001 → <see cref="AccessProfile"/>).
/// </summary>
public interface ISearchUserProfileProvider
{
    /// <summary>Profil de l'utilisateur courant, ou <c>null</c> si non authentifié / profil inconnu.</summary>
    Task<AccessProfile?> GetCurrentAsync(CancellationToken cancellationToken);
}

using Edatadoc.Access.Domain;
using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Modules.Search.Application.Ports;

/// <summary>
/// Règle de visibilité d'une entrée d'index pour un lecteur donné (R-SRC-02, refus par défaut).
///
/// BC-07 ne réécrit PAS la garde d'accès : l'implémentation par défaut réutilise les primitives
/// RÉELLES de BC-08 (<see cref="PermissionScope"/> + ACL de confidentialité, SEC-REQ-32). Le filtrage
/// est appliqué CÔTÉ SERVEUR avant tout renvoi — le client ne reçoit jamais une entrée hors périmètre,
/// pas même son existence (AB-06 : pas de fuite d'existence via la recherche).
/// </summary>
public interface ISearchAccessPolicy
{
    /// <summary>Vrai si le lecteur est habilité à voir cette entrée (Department + Confidentiality Level + Role).</summary>
    bool CanSee(AccessProfile reader, SearchIndexEntry entry);
}

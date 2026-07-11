using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Search.Application.Ports;
using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Modules.Search.Infrastructure;

/// <summary>
/// Implémentation par défaut de <see cref="ISearchAccessPolicy"/> (R-SRC-02), fondée sur les primitives
/// RÉELLES de BC-08 — <see cref="PermissionScope"/> et l'ACL de confidentialité
/// (<see cref="IConfidentialityPolicyStore"/>, SEC-REQ-32). BC-07 ne réécrit pas la garde : il réutilise
/// exactement la même logique de décision que <c>AccessGuard</c> (cloisonnement + habilitation C3), de
/// sorte que la recherche ne peut jamais exposer un objet qu'un accès direct refuserait.
///
/// Ordre d'évaluation (refus par défaut) :
/// <list type="number">
///   <item>Cloisonnement Department : la portée du lecteur doit couvrir la Department propriétaire
///     (entrée non cloisonnée si <c>null</c>) — R-ACC-03, pas de fuite inter-Department.</item>
///   <item>Confidentialité C3 : habilitation explicite requise dans l'ACL (SEC-REQ-07) ; le seul
///     cloisonnement Department ne suffit pas pour du Fortement confidentiel (AB-06).</item>
/// </list>
/// Le niveau C2 (Confidentiel) est visible dès lors que la portée couvre la Department — cohérent avec
/// le modèle BC-08 (« habilité pour ce Department ET ce Confidentiality Level »).
/// </summary>
public sealed class ScopeConfidentialitySearchPolicy : ISearchAccessPolicy
{
    private readonly IConfidentialityPolicyStore _confidentiality;

    public ScopeConfidentialitySearchPolicy(IConfidentialityPolicyStore confidentiality)
    {
        _confidentiality = confidentiality ?? throw new ArgumentNullException(nameof(confidentiality));
    }

    public bool CanSee(AccessProfile reader, SearchIndexEntry entry)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(entry);

        // 1. Cloisonnement Department : hors portée → invisible (indistinguable d'inexistant).
        if (entry.OwnerDepartment is not null && !reader.Scope.Covers(entry.OwnerDepartment))
            return false;

        // 2. Confidentialité C3 : habilitation explicite requise (défense en profondeur, SEC-REQ-07).
        if (entry.Confidentiality == ConfidentialityLevel.HighlyConfidential)
        {
            var department = entry.OwnerDepartment ?? Department.Of("_global");
            if (!_confidentiality.IsEntitled(reader.Role, department, ConfidentialityLevel.HighlyConfidential))
                return false;
        }

        return true;
    }
}

using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Infrastructure;

/// <summary>
/// Adaptateur en mémoire du référentiel des profils (BC-08).
/// Implémentation par défaut du MVP / support de test ; l'adaptateur EF Core (schéma `access`) le
/// remplacera sans toucher au domaine (ports inchangés).
/// </summary>
public sealed class InMemoryAccessProfileStore : IAccessProfileStore
{
    private readonly Dictionary<string, AccessProfile> _profiles = new(StringComparer.Ordinal);

    public bool TryGet(string profileId, out AccessProfile profile)
    {
        if (!string.IsNullOrWhiteSpace(profileId) && _profiles.TryGetValue(profileId.Trim(), out var found))
        {
            profile = found;
            return true;
        }
        profile = null!;
        return false;
    }

    public IReadOnlyCollection<AccessProfile> All() => _profiles.Values.ToList();

    public void Save(AccessProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _profiles[profile.ProfileId] = profile;
    }
}

/// <summary>
/// Adaptateur en mémoire de l'ACL de confidentialité (US-091 — source de vérité unique, SEC-REQ-32).
/// </summary>
public sealed class InMemoryConfidentialityPolicyStore : IConfidentialityPolicyStore
{
    private readonly HashSet<ConfidentialityEntitlement> _entitlements = new();
    private readonly HashSet<Department> _departments = new();

    public bool IsEntitled(Role role, Department department, ConfidentialityLevel level)
        => _entitlements.Contains(new ConfidentialityEntitlement(role, department, level));

    public void Grant(ConfidentialityEntitlement entitlement)
    {
        ArgumentNullException.ThrowIfNull(entitlement);
        _departments.Add(entitlement.Department);
        _entitlements.Add(entitlement);
    }

    public IReadOnlyCollection<ConfidentialityEntitlement> All() => _entitlements.ToList();

    public bool DepartmentExists(Department department) => _departments.Contains(department);

    public void RegisterDepartment(Department department)
    {
        ArgumentNullException.ThrowIfNull(department);
        _departments.Add(department);
    }
}

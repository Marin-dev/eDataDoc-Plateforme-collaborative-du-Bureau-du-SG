namespace Edatadoc.Access.Domain;

/// <summary>
/// Portée d'accès d'un <see cref="AccessProfile"/> (domain-model.md §BC-08 VO `PermissionScope`).
/// Applique le moindre privilège (R-ACC-06) : une portée par Department doit être explicite et non vide ;
/// <see cref="AllDepartmentsScope"/> n'est accordée qu'à des rôles transverses (P02/P03/P05/P07) par l'Admin.
/// </summary>
public sealed class PermissionScope
{
    private readonly HashSet<Department> _departments;

    /// <summary>Vrai si la portée couvre toutes les Departments (rôles transverses uniquement).</summary>
    public bool AllDepartments { get; }

    public IReadOnlyCollection<Department> Departments => _departments;

    private PermissionScope(bool all, IEnumerable<Department> departments)
    {
        AllDepartments = all;
        _departments = new HashSet<Department>(departments);
    }

    /// <summary>Portée bornée à une ou plusieurs Departments. Vide interdite (R-ACC-06, pas de portée élargie par défaut).</summary>
    public static PermissionScope ForDepartments(params Department[] departments)
    {
        if (departments is null || departments.Length == 0)
            throw new ArgumentException(
                "PermissionScope: au moins une Department est requise (R-ACC-06 — aucune portée élargie par défaut).",
                nameof(departments));
        return new PermissionScope(all: false, departments);
    }

    /// <summary>Portée transverse explicite (toutes Departments). À réserver aux rôles habilités.</summary>
    public static PermissionScope AllDepartmentsScope() => new(all: true, Array.Empty<Department>());

    /// <summary>La portée couvre-t-elle cette Department ?</summary>
    public bool Covers(Department department) => AllDepartments || _departments.Contains(department);

    /// <summary>Portée vide (ni transverse, ni Department) — invalide pour un profil.</summary>
    public bool IsEmpty => !AllDepartments && _departments.Count == 0;
}

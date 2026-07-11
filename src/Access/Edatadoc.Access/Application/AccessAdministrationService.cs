using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Application;

/// <summary>Résultat d'une opération d'administration des accès (US-090 / US-091).</summary>
public sealed record AdminResult(bool Success, string Message)
{
    public static AdminResult Ok(string message) => new(true, message);
    public static AdminResult Fail(string message) => new(false, message);
}

/// <summary>
/// Administration des accès, réservée à l'Admin P07 (US-090 gérer profils/rôles ; US-091 configurer
/// cloisonnement Departments + niveaux de confidentialité).
/// RBAC serveur, refus par défaut : toute opération vérifie d'abord la garde (AdministerAccess /
/// ConfigureConfidentiality). Validation d'intégrité (rôle valide, portée non vide, pas d'habilitation
/// orpheline). Toute mutation est journalisée avant/après (R-AUD-01).
/// </summary>
public sealed class AccessAdministrationService
{
    private readonly AccessGuard _guard;
    private readonly IAccessProfileStore _profiles;
    private readonly IConfidentialityPolicyStore _confidentiality;
    private readonly IAccessAuditSink _audit;
    private readonly IClock _clock;

    public AccessAdministrationService(
        AccessGuard guard,
        IAccessProfileStore profiles,
        IConfidentialityPolicyStore confidentiality,
        IAccessAuditSink audit,
        IClock clock)
    {
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
        _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        _confidentiality = confidentiality ?? throw new ArgumentNullException(nameof(confidentiality));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Crée ou met à jour un AccessProfile en moindre privilège (US-090).
    /// <paramref name="roleText"/> et <paramref name="scope"/> sont validés côté serveur : rôle invalide
    /// ou portée vide → rejet clair, aucun profil incohérent créé.
    /// </summary>
    public AdminResult UpsertProfile(AccessProfile caller, string profileId, string roleText, PermissionScope? scope)
    {
        ArgumentNullException.ThrowIfNull(caller);

        if (!IsAdmin(caller, AccessAction.AdministerAccess, "UpsertProfile", profileId))
            return AdminResult.Fail("Action réservée à l'Admin (P07). Refusée et journalisée.");

        // Validation d'intégrité du modèle (US-090 scénario « Validation du modèle »).
        if (string.IsNullOrWhiteSpace(profileId))
            return AdminResult.Fail("ProfileId requis.");
        if (!Enum.TryParse<Role>(roleText, ignoreCase: false, out var role))
            return AdminResult.Fail($"Rôle invalide : '{roleText}'. Enregistrement rejeté.");
        if (scope is null || scope.IsEmpty)
            return AdminResult.Fail("PermissionScope requis et non vide (moindre privilège, R-ACC-06).");

        var before = _profiles.TryGet(profileId, out var existing) ? Describe(existing) : "(absent)";
        var target = new AccessProfile(profileId, role, scope); // le ctor renforce à nouveau les invariants
        _profiles.Save(target);

        AuditAdmin(caller, "UpsertProfile", profileId, $"before={before}; after={Describe(target)}");
        return AdminResult.Ok($"Profil {profileId} enregistré avec exactement le périmètre accordé.");
    }

    /// <summary>
    /// Configure une habilitation de confidentialité (US-091) : (Role, Department, Level) → ACL applicative.
    /// La Department doit exister (pas d'habilitation orpheline). Journalisé avant/après.
    /// </summary>
    public AdminResult GrantConfidentiality(AccessProfile caller, Role role, Department department, ConfidentialityLevel level)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(department);

        if (!IsAdmin(caller, AccessAction.ConfigureConfidentiality, "GrantConfidentiality", department.Code))
            return AdminResult.Fail("Configuration réservée à l'Admin (P07). Refusée et journalisée.");

        // Cohérence de l'ACL (US-091 scénario « Validation de cohérence »).
        if (!_confidentiality.DepartmentExists(department))
            return AdminResult.Fail($"Department inexistante : '{department.Code}'. Habilitation orpheline rejetée ; ACL inchangée.");

        var before = _confidentiality.IsEntitled(role, department, level) ? "déjà habilité" : "non habilité";
        _confidentiality.Grant(new ConfidentialityEntitlement(role, department, level));

        AuditAdmin(caller, "GrantConfidentiality",
            $"{role}/{department.Code}/{level}", $"before={before}; after=habilité");
        return AdminResult.Ok($"Habilitation {role} → {department.Code} ({level}) enregistrée dans l'ACL applicative.");
    }

    /// <summary>Vue à plat des profils (onglet « Gestion des accès » — états Chargement/Vide/Erreur côté UI).</summary>
    public IReadOnlyCollection<AccessProfile> ListProfiles() => _profiles.All();

    private bool IsAdmin(AccessProfile caller, AccessAction action, string operation, string targetRef)
    {
        var decision = _guard.Authorize(caller, action, resource: null);
        if (decision.IsDenied)
            AuditAdmin(caller, operation + ":DENIED", targetRef, "non-admin");
        return decision.IsPermitted;
    }

    private void AuditAdmin(AccessProfile caller, string operation, string? targetRef, string detail)
    {
        _audit.Record(new AccessAuditEntry(
            _clock.UtcNow,
            caller.ProfileId,
            operation,
            ResourceId: targetRef,
            BoundedContext: "BC-08",
            Path: AccessPath.Api,
            Outcome: operation.EndsWith(":DENIED", StringComparison.Ordinal) ? "Denied" : "Permitted",
            ReasonCode: detail));
    }

    private static string Describe(AccessProfile p)
    {
        var scope = p.Scope.AllDepartments
            ? "AllDepartments"
            : string.Join("|", p.Scope.Departments.Select(d => d.Code));
        return $"{p.Role}:[{scope}]";
    }
}

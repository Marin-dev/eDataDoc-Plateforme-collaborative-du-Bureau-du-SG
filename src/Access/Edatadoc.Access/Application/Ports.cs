using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Application;

/// <summary>Horloge serveur (les horodatages d'audit doivent être serveur, jamais client — US-001/US-003).</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

/// <summary>Horloge réelle.</summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

/// <summary>
/// Entrée de journal d'audit — sans donnée sensible superflue (R-NOT-01 par analogie ; US-003).
/// Le contenu de la ressource n'est jamais journalisé, seulement sa référence.
/// </summary>
public sealed record AccessAuditEntry(
    DateTimeOffset TimestampUtc,
    string ProfileId,
    string ActionOrEvent,
    string? ResourceId,
    string? BoundedContext,
    AccessPath Path,
    string Outcome,      // "Permitted" | "Denied" | "Blocked"
    string? ReasonCode);

/// <summary>
/// PORT vers le journal d'audit append-only (BC-10, contrat TRANSVERSE possédé par une autre lane).
/// BC-08 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur append-only est fourni
/// par la lane BC-10. Ici, seule une implémentation de test (double) existe.
/// </summary>
public interface IAccessAuditSink
{
    void Record(AccessAuditEntry entry);
}

/// <summary>Nature de l'environnement d'exécution (garde-fou mode simulé — US-093 / SEC-REQ-02).</summary>
public enum EnvironmentKind
{
    NonProduction,
    Production,
    Unknown
}

/// <summary>
/// PORT de résolution de l'environnement. Peut lever une exception si le service de configuration
/// est indisponible (US-093 : état Erreur → fail-closed).
/// </summary>
public interface ISystemEnvironment
{
    EnvironmentKind Resolve();
}

/// <summary>Persistance des profils d'accès connus (référentiel BC-08). Adaptateur réel = EF Core (post-scaffold).</summary>
public interface IAccessProfileStore
{
    bool TryGet(string profileId, out AccessProfile profile);
    IReadOnlyCollection<AccessProfile> All();
    void Save(AccessProfile profile);
}

/// <summary>Habilitation de confidentialité : un <see cref="Role"/> peut accéder à un niveau donné pour une Department.</summary>
public sealed record ConfidentialityEntitlement(Role Role, Department Department, ConfidentialityLevel Level);

/// <summary>
/// ACL applicative des habilitations de confidentialité (US-091). SOURCE DE VÉRITÉ unique du cloisonnement
/// C3 (SEC-REQ-32) : aucun contournement par un autre canal. Adaptateur réel = EF Core (post-scaffold).
/// </summary>
public interface IConfidentialityPolicyStore
{
    bool IsEntitled(Role role, Department department, ConfidentialityLevel level);
    void Grant(ConfidentialityEntitlement entitlement);
    IReadOnlyCollection<ConfidentialityEntitlement> All();
    bool DepartmentExists(Department department);
    void RegisterDepartment(Department department);
}

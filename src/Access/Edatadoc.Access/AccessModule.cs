using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;

namespace Edatadoc.Access;

/// <summary>
/// Composition root du Bounded Context BC-08 (Access &amp; Confidentiality).
/// Point d'entrée unique du CONTRAT TRANSVERSE consommé par les autres lanes :
/// <see cref="Guard"/> (autorisation serveur), <see cref="Login"/> (connexion simulée),
/// <see cref="ModeGuard"/> (garde-fou production), <see cref="Administration"/> (admin P07).
///
/// Les frontières transverses possédées par d'AUTRES lanes sont branchées par PORT :
/// <see cref="IAccessAuditSink"/> (journal d'audit BC-10) et <see cref="ISystemEnvironment"/>.
/// BC-08 les appelle sans les réécrire.
/// </summary>
public sealed class AccessModule
{
    public AuthorizationMatrix Matrix { get; }
    public IAccessProfileStore Profiles { get; }
    public IConfidentialityPolicyStore Confidentiality { get; }
    public AccessGuard Guard { get; }
    public SimulatedModeGuard ModeGuard { get; }
    public SimulatedLoginService Login { get; }
    public AccessAdministrationService Administration { get; }

    public AccessModule(
        IAccessAuditSink audit,
        ISystemEnvironment environment,
        IClock? clock = null,
        AuthorizationMatrix? matrix = null,
        IAccessProfileStore? profiles = null,
        IConfidentialityPolicyStore? confidentiality = null,
        bool seedMvpDefaults = true)
    {
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(environment);

        var theClock = clock ?? new SystemClock();
        Matrix = matrix ?? AuthorizationMatrix.Default();
        Profiles = profiles ?? new InMemoryAccessProfileStore();
        Confidentiality = confidentiality ?? new InMemoryConfidentialityPolicyStore();

        Guard = new AccessGuard(Matrix, Confidentiality, audit, theClock);
        ModeGuard = new SimulatedModeGuard(environment, audit, theClock);
        Login = new SimulatedLoginService(Profiles, ModeGuard, audit, theClock);
        Administration = new AccessAdministrationService(Guard, Profiles, Confidentiality, audit, theClock);

        if (seedMvpDefaults)
            SeedMvpDefaults();
    }

    /// <summary>
    /// Amorce les Departments, profils simulés P01..P07 et habilitations C3 par défaut du MVP.
    /// Ce jeu par défaut est ensuite gouverné par l'Admin (US-090 / US-091) ; il n'accorde AUCUNE
    /// portée élargie implicite (moindre privilège).
    /// </summary>
    private void SeedMvpDefaults()
    {
        var finance = Department.Of("Finance");
        var hr = Department.Of("HR");
        var protocol = Department.Of("Protocol");
        var deptA = Department.Of("DeptA");
        var deptB = Department.Of("DeptB");

        foreach (var d in new[] { finance, hr, protocol, deptA, deptB })
            Confidentiality.RegisterDepartment(d);

        // Profils simulés connus (US-001 : validés côté serveur).
        Profiles.Save(new AccessProfile("P01", Role.P01_SGL, PermissionScope.AllDepartmentsScope()));
        Profiles.Save(new AccessProfile("P02", Role.P02_SGM, PermissionScope.AllDepartmentsScope()));
        Profiles.Save(new AccessProfile("P03", Role.P03_DSG, PermissionScope.AllDepartmentsScope()));
        Profiles.Save(new AccessProfile("P04-FIN", Role.P04_DEPT, PermissionScope.ForDepartments(finance)));
        Profiles.Save(new AccessProfile("P04-A", Role.P04_DEPT, PermissionScope.ForDepartments(deptA)));
        Profiles.Save(new AccessProfile("P04-B", Role.P04_DEPT, PermissionScope.ForDepartments(deptB)));
        Profiles.Save(new AccessProfile("P05", Role.P05_Support, PermissionScope.AllDepartmentsScope()));
        Profiles.Save(new AccessProfile("P06", Role.P06_MissionHRFinance, PermissionScope.ForDepartments(hr, finance, protocol)));
        Profiles.Save(new AccessProfile("P07", Role.P07_Admin, PermissionScope.AllDepartmentsScope()));

        // Habilitation C3 par défaut : P06 (Mission/Protocol/HR/Finance) sur RH, Finance, protocole.
        Confidentiality.Grant(new ConfidentialityEntitlement(Role.P06_MissionHRFinance, hr, ConfidentialityLevel.HighlyConfidential));
        Confidentiality.Grant(new ConfidentialityEntitlement(Role.P06_MissionHRFinance, finance, ConfidentialityLevel.HighlyConfidential));
        Confidentiality.Grant(new ConfidentialityEntitlement(Role.P06_MissionHRFinance, protocol, ConfidentialityLevel.HighlyConfidential));
    }
}

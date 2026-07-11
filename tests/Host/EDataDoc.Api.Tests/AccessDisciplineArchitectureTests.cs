using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Mission.Application;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// Test d'architecture A-DISC (owner @qa / @architecture-reviewer, G6) — discipline d'appel de la garde d'accès.
///
/// Invariant vérifié (DEC-0072, « point de vérité unique role × action ») : la décision role × action est
/// gouvernée par UNE seule table — <see cref="AuthorizationMatrix.Default"/> — dont <see cref="AccessGuard"/>
/// est le front serveur. Les politiques d'écriture des modules (BC-02 Mission, BC-04 Documents) ne
/// RÉÉCRIVENT pas cette décision : elles DÉLÈGUENT à la matrice partagée. Ce test échoue dès qu'un module
/// réintroduit une table de rôles locale divergente (la régression que A-DISC doit empêcher), ou dès que la
/// garde cesse d'être fidèle à la matrice.
///
/// Aucune nouvelle librairie (politique de dépendances) : xUnit + réflexion/appels directs sur le contrat BC-08.
/// </summary>
public sealed class AccessDisciplineArchitectureTests
{
    private static readonly Role[] AllRoles = (Role[])System.Enum.GetValues(typeof(Role));
    private static readonly AccessAction[] AllActions = (AccessAction[])System.Enum.GetValues(typeof(AccessAction));

    /// <summary>
    /// La table de référence est déterministe : deux instances <c>Default()</c> décident à l'identique pour
    /// TOUTE paire (role, action). Garantit une source de vérité unique et stable (pas de dérive non contrôlée).
    /// </summary>
    [Fact]
    public void Matrix_Default_is_a_single_deterministic_source_of_truth()
    {
        var a = AuthorizationMatrix.Default();
        var b = AuthorizationMatrix.Default();

        foreach (var role in AllRoles)
        foreach (var action in AllActions)
            Assert.Equal(a.IsPermitted(role, action), b.IsPermitted(role, action));
    }

    /// <summary>
    /// <see cref="AccessGuard"/> est un FRONT FIDÈLE de la matrice : pour toute action globale (sans ressource
    /// cloisonnée) et tout rôle, la garde autorise si et seulement si la matrice autorise. Prouve que la garde
    /// n'introduit ni durcissement ni assouplissement caché pour la capacité role × action.
    /// </summary>
    [Fact]
    public void AccessGuard_is_faithful_to_the_matrix_for_global_actions()
    {
        var matrix = AuthorizationMatrix.Default();
        var module = new AccessModule(new NoopAuditSink(), new FixedEnvironment(EnvironmentKind.NonProduction), matrix: matrix);
        var guard = module.Guard;

        foreach (var role in AllRoles)
        {
            var profile = new AccessProfile(role.ToString(), role, PermissionScope.AllDepartmentsScope());

            foreach (var action in AllActions)
            {
                if (!AccessActions.IsGlobal(action))
                    continue; // les actions cloisonnées exigent une ressource : hors de portée de ce contrôle de capacité.

                var permittedByGuard = guard.Authorize(profile, action, resource: null).IsPermitted;
                Assert.Equal(matrix.IsPermitted(role, action), permittedByGuard);
            }
        }
    }

    /// <summary>
    /// Les politiques de COMMANDE des modules ne divergent JAMAIS de la matrice partagée : chaque prédicat
    /// <c>CanX(role)</c> est exactement <c>matrix.IsPermitted(role, action)</c>. C'est le cœur d'A-DISC :
    /// un module qui recoderait une table de rôles locale (au lieu de déléguer à la garde) ferait échouer ce test.
    /// </summary>
    [Theory]
    [MemberData(nameof(ModulePolicyDelegations))]
    public void Module_command_policies_do_not_diverge_from_the_central_matrix(
        string policyName, AccessAction action, System.Func<Role, bool> modulePredicate)
    {
        var matrix = AuthorizationMatrix.Default();

        foreach (var role in AllRoles)
        {
            Assert.True(
                matrix.IsPermitted(role, action) == modulePredicate(role),
                $"{policyName} diverge de la matrice partagée (DEC-0072) pour {role}/{action} : " +
                $"module={modulePredicate(role)}, matrice={matrix.IsPermitted(role, action)}.");
        }
    }

    public static TheoryData<string, AccessAction, System.Func<Role, bool>> ModulePolicyDelegations() => new()
    {
        // BC-02 Mission (US-020/021/022)
        { "MissionCommandPolicy.CanProvision", AccessAction.ProvisionMission, MissionCommandPolicy.CanProvision },
        { "MissionCommandPolicy.CanTransition", AccessAction.TransitionMission, MissionCommandPolicy.CanTransition },
        { "MissionCommandPolicy.CanAttachLogistics", AccessAction.AttachLogistics, MissionCommandPolicy.CanAttachLogistics },
        // BC-04 Documents (US-040..044)
        { "DocumentsCommandPolicy.CanConsolidate", AccessAction.ConsolidateContributions, DocumentsCommandPolicy.CanConsolidate },
        { "DocumentsCommandPolicy.CanAssemble", AccessAction.AssembleFinalDocument, DocumentsCommandPolicy.CanAssemble },
        { "DocumentsCommandPolicy.CanUpload", AccessAction.UploadFinalDocument, DocumentsCommandPolicy.CanUpload },
        { "DocumentsCommandPolicy.CanMarkSourceOfTruth", AccessAction.MarkSourceOfTruth, DocumentsCommandPolicy.CanMarkSourceOfTruth },
        { "DocumentsCommandPolicy.CanSubmitForSignOff", AccessAction.SubmitForSignOff, DocumentsCommandPolicy.CanSubmitForSignOff },
    };

    private sealed class NoopAuditSink : IAccessAuditSink
    {
        public void Record(AccessAuditEntry entry) { }
    }

    private sealed class FixedEnvironment : ISystemEnvironment
    {
        private readonly EnvironmentKind _kind;
        public FixedEnvironment(EnvironmentKind kind) => _kind = kind;
        public EnvironmentKind Resolve() => _kind;
    }
}

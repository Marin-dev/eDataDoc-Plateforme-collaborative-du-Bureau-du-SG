using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>US-091 — Configurer le cloisonnement Departments et les niveaux de confidentialité.</summary>
public static class Us091ConfidentialityTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-091 — Configurer cloisonnement Departments + niveaux de confidentialité");

        // Scenario: Configuration nominale du cloisonnement (habilitation Finance/Confidentiel).
        {
            var ctx = new TestContext();
            var admin = ctx.Profile("P07");
            var result = ctx.Module.Administration.GrantConfidentiality(
                admin, Role.P05_Support, Department.Of("Finance"), ConfidentialityLevel.Confidential);
            t.Check("Admin habilite un profil (Finance/Confidentiel) → succès", result.Success);
            t.Check("Habilitation enregistrée dans l'ACL applicative",
                ctx.Module.Confidentiality.IsEntitled(Role.P05_Support, Department.Of("Finance"), ConfidentialityLevel.Confidential));
            t.Check("Action journalisée", ctx.Audit.Has("GrantConfidentiality", "Permitted"));
        }

        // Scenario: Refus C3 après configuration (abuse AB-02) — un rôle NON habilité C3 reste refusé.
        {
            var ctx = new TestContext();
            var admin = ctx.Profile("P07");
            // On habilite P05 au niveau Confidentiel (C2) seulement — PAS au C3.
            ctx.Module.Administration.GrantConfidentiality(
                admin, Role.P05_Support, Department.Of("HR"), ConfidentialityLevel.Confidential);

            var p05 = ctx.Profile("P05");
            var hrC3 = new ResourceDescriptor("hr-c3-doc", "BC-04", Department.Of("HR"), ConfidentialityLevel.HighlyConfidential);
            var decision = ctx.Module.Guard.Authorize(p05, AccessAction.ReadDocument, hrC3, AccessPath.Direct);
            t.Check("AB-02 : rôle non habilité C3 → refusé après configuration", decision.IsDenied);
            t.Check("AB-02 : refus C3 journalisé", ctx.Audit.HasDeniedWith(DenialReason.ConfidentialityNotEntitled));
        }

        // Scenario: Validation de cohérence de l'ACL — Department inexistante rejetée.
        {
            var ctx = new TestContext();
            var admin = ctx.Profile("P07");
            var result = ctx.Module.Administration.GrantConfidentiality(
                admin, Role.P06_MissionHRFinance, Department.Of("GhostDept"), ConfidentialityLevel.HighlyConfidential);
            t.Check("Department inexistante → habilitation rejetée", !result.Success);
            t.Check("ACL reste cohérente (aucune habilitation orpheline)",
                !ctx.Module.Confidentiality.IsEntitled(Role.P06_MissionHRFinance, Department.Of("GhostDept"), ConfidentialityLevel.HighlyConfidential));
        }

        // Scenario: Non-admin refusé.
        {
            var ctx = new TestContext();
            var p04 = ctx.Profile("P04-A");
            var result = ctx.Module.Administration.GrantConfidentiality(
                p04, Role.P04_DEPT, Department.Of("Finance"), ConfidentialityLevel.HighlyConfidential);
            t.Check("Non-admin configure cloisonnement → refusé", !result.Success);
            t.Check("Refus journalisé", ctx.Audit.Has("GrantConfidentiality:DENIED", "Denied"));
        }
    }
}

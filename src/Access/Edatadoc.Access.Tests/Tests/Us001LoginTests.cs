using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>US-001 — Connexion simulée par sélection de profil (critères d'acceptation Gherkin).</summary>
public static class Us001LoginTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-001 — Connexion simulée par sélection de profil");

        // Scenario: Sélection nominale d'un profil (non-production).
        {
            var ctx = new TestContext(EnvironmentKind.NonProduction);
            var result = ctx.Module.Login.SelectProfile("operator-1", "P05");
            t.Check("Sélection nominale P05 → succès", result.Success);
            t.Check("Événement AccessProfileSelected émis", result.DomainEvent == "AccessProfileSelected");
            t.Check("Sélection journalisée (Permitted)", ctx.Audit.Has("AccessProfileSelected", "Permitted"));
        }

        // Scenario: Le profil porte rôle ET portées (moindre privilège) — P04/Finance.
        {
            var ctx = new TestContext();
            var result = ctx.Module.Login.SelectProfile("op", "P04-FIN");
            t.Check("P04-FIN sélectionné", result is { Success: true, Profile: not null });
            t.Check("Rôle P04_DEPT porté", result.Profile!.Role == Role.P04_DEPT);
            t.Check("Portée couvre Finance", result.Profile!.Scope.Covers(Department.Of("Finance")));
            t.Check("Portée NE couvre PAS HR (aucune portée élargie, R-ACC-06)",
                !result.Profile!.Scope.Covers(Department.Of("HR")));
        }

        // Scenario négatif: Profil inconnu refusé (validation des entrées).
        {
            var ctx = new TestContext();
            var unknown = ctx.Module.Login.SelectProfile("op", "P99-GHOST");
            t.Check("Profil inconnu → refusé", !unknown.Success);
            t.Check("Aucun profil chargé", unknown.Profile is null);
            t.Check("Motif UnknownProfile", unknown.Reason == DenialReason.UnknownProfile);
            t.Check("Tentative journalisée (Denied/UnknownProfile)",
                ctx.Audit.HasDeniedWith(DenialReason.UnknownProfile));

            var malformed = ctx.Module.Login.SelectProfile("op", "   ");
            t.Check("Profil malformé (vide) → refusé", !malformed.Success && malformed.Reason == DenialReason.UnknownProfile);
        }

        // Scenario abuse: Mode simulé interdit en production (SEC-REQ-02).
        {
            var ctx = new TestContext(EnvironmentKind.Production);
            var blocked = ctx.Module.Login.SelectProfile("op", "P05");
            t.Check("Production → activation refusée par le garde-fou", !blocked.Success);
            t.Check("Motif SimulatedModeBlocked", blocked.Reason == DenialReason.SimulatedModeBlocked);
            t.Check("Aucun profil simulé appliqué", blocked.Profile is null);
            t.Check("Tentative bloquée journalisée", ctx.Audit.Has("ActivateSimulatedMode", "Blocked"));
        }

        // Scenario: Le mode simulé ne contourne pas la garde serveur (P04 Department A hors périmètre).
        {
            var ctx = new TestContext();
            var login = ctx.Module.Login.SelectProfile("op", "P04-A");
            var draftB = new ResourceDescriptor("draft-b1", "BC-03", Department.Of("DeptB"), ConfidentialityLevel.PublicInternal);
            var decision = ctx.Module.Guard.Authorize(login.Profile!, AccessAction.ReadDraft, draftB, AccessPath.Direct);
            t.Check("Profil simulé n'affaiblit pas la garde (403 hors périmètre)", decision.IsDenied);
        }
    }
}

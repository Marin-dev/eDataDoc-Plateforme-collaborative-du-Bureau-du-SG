using Edatadoc.Access.Application;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>US-093 — Garde-fou empêchant le mode simulé en production (fail-closed).</summary>
public static class Us093ProdGuardTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-093 — Garde-fou mode simulé en production (fail-closed)");

        // Scenario: Activation autorisée hors production.
        {
            var ctx = new TestContext(EnvironmentKind.NonProduction);
            var eval = ctx.Module.ModeGuard.Evaluate("devops-1");
            t.Check("Non-production → mode simulé autorisé", eval.Allowed);
            t.Check("Activation journalisée avec l'environnement cible",
                ctx.Audit.Entries.Any(e => e.ActionOrEvent == "ActivateSimulatedMode"
                    && e.Outcome == "Permitted" && e.ReasonCode == "NonProduction"));
        }

        // Scenario: Blocage en production (abuse / fail-safe).
        {
            var ctx = new TestContext(EnvironmentKind.Production);
            var eval = ctx.Module.ModeGuard.Evaluate("devops-1");
            t.Check("Production → activation bloquée (fail-closed)", !eval.Allowed);
            t.Check("Message SEC-REQ-02", eval.Message.Contains("production"));
            t.Check("Tentative bloquée journalisée",
                ctx.Audit.Entries.Any(e => e.ActionOrEvent == "ActivateSimulatedMode"
                    && e.Outcome == "Blocked" && e.ReasonCode == "Production"));
        }

        // Scenario: Fail-closed sur environnement indéterminé.
        {
            var ctx = new TestContext(EnvironmentKind.Unknown);
            var eval = ctx.Module.ModeGuard.Evaluate("devops-1");
            t.Check("Environnement indéterminé → refus par défaut", !eval.Allowed);
            t.Check("Signalé comme environnement non fiable", eval.EnvironmentUnavailable);
            t.Check("Tentative journalisée (Blocked/Unknown)",
                ctx.Audit.Entries.Any(e => e.Outcome == "Blocked" && e.ReasonCode == "Unknown"));
        }

        // Scenario: État Erreur du garde-fou (service de configuration indisponible).
        {
            var ctx = new TestContext();
            ctx.Environment.Unavailable = true; // le service lève une exception
            var eval = ctx.Module.ModeGuard.Evaluate("devops-1");
            t.Check("Service indisponible → refus par défaut (fail-closed)", !eval.Allowed);
            t.Check("État Erreur remonté à l'opérateur", eval.EnvironmentUnavailable);
            t.Check("Tentative journalisée (EnvironmentUnavailable)",
                ctx.Audit.Entries.Any(e => e.Outcome == "Blocked" && e.ReasonCode == "EnvironmentUnavailable"));
        }
    }
}

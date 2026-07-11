using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;

namespace EDataDoc.Modules.Planning.Tests.Tests;

/// <summary>US-011 — Enregistrer une invitation d'engagement.</summary>
public static class Us011RegisterTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-011 — Enregistrer une invitation d'engagement");

        static RegisterEngagementCommand ValidCommand(string title = "Visite officielle", EngagementType type = EngagementType.Meeting) => new()
        {
            Title = title,
            Type = type,
            Country = "France",
            Location = "Paris",
            Start = new DateTimeOffset(2026, 9, 1, 9, 0, 0, TimeSpan.Zero),
            End = new DateTimeOffset(2026, 9, 1, 18, 0, 0, TimeSpan.Zero),
            Confidentiality = ConfidentialityLevel.PublicInternal,
        };

        // Scenario: Enregistrement nominal d'une invitation (P05).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var result = ctx.Module.Registration.Register(p05, ValidCommand());

            t.Check("Enregistrement réussi", result.Success);
            t.Check("Engagement à l'état Pending", result.Value!.Decision.Status == DecisionStatus.Pending);
            t.Check("Création journalisée (qui, quand)", ctx.Audit.Has("EngagementIdentified", "Recorded"));

            // Apparaît dans le calendrier selon sa classification (public → visible du support P05).
            var cal = ctx.Module.Calendar.GetCalendar(p05,
                new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero));
            t.Check("Apparaît dans le calendrier après enregistrement", cal.Value!.Any(i => i.EngagementId == result.Value!.Id.Value));
        }

        // Scenario (sécurité, R-AUDIT-08) : défaut de classification = le plus restrictif applicable.
        // Une commande SANS classification explicite ne retombe JAMAIS sur le moins restrictif.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            // Commande construite sans fixer Confidentiality : le défaut du domaine doit s'appliquer.
            var cmd = new RegisterEngagementCommand
            {
                Title = "Invitation sans classification explicite",
                Type = EngagementType.Meeting,
                Country = "France",
                Location = "Paris",
                Start = new DateTimeOffset(2026, 9, 1, 9, 0, 0, TimeSpan.Zero),
                End = new DateTimeOffset(2026, 9, 1, 18, 0, 0, TimeSpan.Zero),
            };
            var result = ctx.Module.Registration.Register(p05, cmd);

            t.Check("Enregistrement réussi (défaut appliqué)", result.Success);
            t.Check("Défaut = plus restrictif applicable (C3), jamais PublicInternal",
                result.Value!.Confidentiality == ConfidentialityLevel.HighlyConfidential);
        }

        // Scenario: Validation - DateRange invalide (R-ENG-01).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var cmd = ValidCommand() with { Start = new DateTimeOffset(2026, 9, 2, 9, 0, 0, TimeSpan.Zero), End = new DateTimeOffset(2026, 9, 1, 9, 0, 0, TimeSpan.Zero) };
            var result = ctx.Module.Registration.Register(p05, cmd);

            t.Check("DateRange invalide → refusé", !result.Success);
            t.Check("Erreur de champ sur DateRange (R-ENG-01)", result.Field == "DateRange");
        }

        // Scenario: Validation - EngagementType hors liste.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var cmd = ValidCommand() with { Type = (EngagementType)999 };
            var result = ctx.Module.Registration.Register(p05, cmd);

            t.Check("EngagementType hors ensemble fermé → refusé serveur", !result.Success);
            t.Check("Erreur de champ EngagementType", result.Field == "EngagementType");
        }

        // Scenario: Abuse - neutralisation XSS stocké dans Title (SEC-REQ-19).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var cmd = ValidCommand(title: "<script>alert(1)</script>Sommet");
            var result = ctx.Module.Registration.Register(p05, cmd);

            t.Check("Enregistrement accepté", result.Success);
            // Doctrine R-G5-01 / ADR-0001 : stockage BRUT/canonique, échappement au sink de sortie.
            t.Check("La valeur est stockée brute (canonique, sans double-encodage)",
                result.Value!.Title == "<script>alert(1)</script>Sommet");
            t.Check("Aucune entité HTML injectée au stockage", !result.Value!.Title.Contains("&lt;"));
            // PREUVE de l'échappement de sortie au transport JSON (encodeur HTML-safe par défaut).
            var jsonOut = System.Text.Json.JsonSerializer.Serialize(new { title = result.Value!.Title });
            t.Check("Sortie JSON : <script> échappé (inerte au transport)", !jsonOut.Contains("<script>"));
            t.Check("Sortie JSON : '<' encodé en \\u003c", jsonOut.IndexOf("u003c", System.StringComparison.OrdinalIgnoreCase) >= 0);
        }

        // Scenario (sécurité) : un rôle non habilité à la saisie (P02) tente d'enregistrer → refus serveur.
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            var result = ctx.Module.Registration.Register(p02, ValidCommand());

            t.Check("Rôle non-P05 → enregistrement refusé (garde serveur)", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée", ctx.Audit.Has("RegisterInvitation", "Denied"));
        }

        // Scenario: État Erreur service indisponible (aucune donnée perdue côté client).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.Store.SimulateUnavailable = true;
            var result = ctx.Module.Registration.Register(p05, ValidCommand());

            t.Check("Service indisponible → état Erreur (reprise possible)", result.Failure == FailureKind.Unavailable);
        }
    }
}

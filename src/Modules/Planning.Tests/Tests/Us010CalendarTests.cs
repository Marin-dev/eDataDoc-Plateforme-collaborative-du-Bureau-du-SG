using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;

namespace EDataDoc.Modules.Planning.Tests.Tests;

/// <summary>US-010 — Consulter le calendrier des missions.</summary>
public static class Us010CalendarTests
{
    private static readonly DateTimeOffset From = new(2026, 8, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = new(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset InWindow = new(2026, 8, 15, 10, 0, 0, TimeSpan.Zero);

    public static void Run(TestRunner t)
    {
        t.Section("US-010 — Consulter le calendrier des missions");

        // Scenario: Consultation nominale du calendrier public par le staff (P05).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var pub = ctx.Seed("Conférence publique", ConfidentialityLevel.PublicInternal, InWindow, InWindow.AddHours(2));

            var result = ctx.Module.Calendar.GetCalendar(p05, From, To);
            t.Check("Lecture réussie", result.Success);
            t.Check("Engagement public visible du support (P05)", result.Value!.Any(i => i.EngagementId == pub.Id.Value));
        }

        // Scenario: Un membre du groupe restreint voit le périmètre interne (P02 / C2).
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM);
            var c2 = ctx.Seed("Entretien confidentiel", ConfidentialityLevel.Confidential, InWindow, InWindow.AddHours(1));

            var result = ctx.Module.Calendar.GetCalendar(p02, From, To);
            t.Check("Engagement interne C2 visible du groupe restreint (P02)", result.Value!.Any(i => i.EngagementId == c2.Id.Value));
            t.Check("Accès au périmètre confidentiel journalisé", ctx.Audit.Has("ConfidentialCalendarAccessed", "Permitted"));
        }

        // Scenario: Cloisonnement - un rôle non-P02 ne voit pas les engagements confidentiels (C3).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var c3 = ctx.Seed("Dossier RH sensible", ConfidentialityLevel.HighlyConfidential, InWindow, InWindow.AddHours(1));

            var result = ctx.Module.Calendar.GetCalendar(p05, From, To);
            t.Check("Engagement C3 NON rendu pour un rôle non habilité", result.Value!.All(i => i.EngagementId != c3.Id.Value));
            t.Check("Aucune trace de son existence dans la réponse (liste ne le contient pas)",
                !result.Value!.Any(i => i.Title.Contains("RH sensible")));
        }

        // Scenario: État Vide (aucun engagement sur la période).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            // Un engagement HORS fenêtre : ne doit pas apparaître.
            ctx.Seed("Hors période", ConfidentialityLevel.PublicInternal, To.AddDays(30), To.AddDays(30).AddHours(1));

            var result = ctx.Module.Calendar.GetCalendar(p05, From, To);
            t.Check("État Vide : aucune mission sur la période", result.Success && result.Value!.Count == 0);
        }

        // Scenario: Validation des paramètres de période (bornes serveur).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var result = ctx.Module.Calendar.GetCalendar(p05, To, From); // inversé
            t.Check("Période inversée → refus de validation serveur", result.Failure == FailureKind.Validation);
        }

        // Scenario: État Erreur (service de lecture indisponible), sans fuite de données confidentielles.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.Seed("Confidentiel", ConfidentialityLevel.Confidential, InWindow, InWindow.AddHours(1));
            ctx.Store.SimulateReadUnavailable = true;

            var result = ctx.Module.Calendar.GetCalendar(p05, From, To);
            t.Check("Service indisponible → état Erreur (reprise)", result.Failure == FailureKind.Unavailable);
            t.Check("Aucune donnée d'engagement divulguée dans l'erreur", result.Value is null);
        }

        // Scenario (R-AUDIT-09) : FilterBar type d'engagement — recharge serveur ne retient que le type demandé.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            var visit = ctx.Seed("Visite officielle", ConfidentialityLevel.PublicInternal, InWindow, InWindow.AddHours(2), EngagementType.Visit);
            ctx.Seed("Réunion de cadrage", ConfidentialityLevel.PublicInternal, InWindow, InWindow.AddHours(1), EngagementType.Meeting);

            var filtered = ctx.Module.Calendar.GetCalendar(p05, From, To, typeFilter: EngagementType.Visit);
            t.Check("Filtre type=Visit → seule la Visite est retenue", filtered.Value!.Count == 1 && filtered.Value![0].EngagementId == visit.Id.Value);
        }

        // Scenario (R-AUDIT-09) : FilterBar confidentialité — raffinage POST-visibilité (jamais un contournement).
        {
            var ctx = new TestContext();
            var p02 = TestContext.Profile(Role.P02_SGM); // groupe restreint : voit l'interne
            ctx.Seed("Public", ConfidentialityLevel.PublicInternal, InWindow, InWindow.AddHours(1));
            var c2 = ctx.Seed("Confidentiel C2", ConfidentialityLevel.Confidential, InWindow, InWindow.AddHours(1));

            var filtered = ctx.Module.Calendar.GetCalendar(p02, From, To, confidentialityFilter: ConfidentialityLevel.Confidential);
            t.Check("Filtre confidentialité=Confidential → seul l'engagement C2 est retenu",
                filtered.Value!.Count == 1 && filtered.Value![0].EngagementId == c2.Id.Value);
        }

        // Scenario (R-AUDIT-09, abuse) : le filtre confidentialité N'EXPOSE PAS un objet hors périmètre.
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support); // hors groupe restreint : ne voit pas C3
            ctx.Seed("Public", ConfidentialityLevel.PublicInternal, InWindow, InWindow.AddHours(1));
            ctx.Seed("Dossier RH C3", ConfidentialityLevel.HighlyConfidential, InWindow, InWindow.AddHours(1));

            var filtered = ctx.Module.Calendar.GetCalendar(p05, From, To, confidentialityFilter: ConfidentialityLevel.HighlyConfidential);
            t.Check("Filtrer sur C3 en tant que non-habilité → aucun objet (pas de contournement, R-ACC-06)",
                filtered.Success && filtered.Value!.Count == 0);
        }
    }
}

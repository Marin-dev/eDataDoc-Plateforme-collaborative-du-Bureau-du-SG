using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>US-071 — Enrichir le Mission Report (métadonnées, sans nominatif).</summary>
public static class Us071EnrichReportTests
{
    private static EnrichReportCommand ValidCommand(string missionId, TestContext ctx, IReadOnlyList<PersonDescriptorInput>? people = null) =>
        new()
        {
            MissionId = missionId,
            EventTitle = "Sommet bilatéral",
            StartDate = ctx.Clock.UtcNow,
            EndDate = ctx.Clock.UtcNow.AddDays(2),
            Location = "Genève",
            Country = "Suisse",
            People = people ?? Array.Empty<PersonDescriptorInput>()
        };

    public static void Run(TestRunner t)
    {
        t.Section("US-071 — Enrichir le Mission Report (sans nominatif)");

        // Scenario: R-REP-01 — le report est auto-créé Unpublished (jamais manuellement).
        {
            var ctx = new TestContext();
            var created = ctx.Module.Reports.AutoCreateOnMissionProvisioned("M-2026-014", ConfidentialityLevel.PublicInternal);
            t.Check("Report auto-créé (R-REP-01)", created.Success);
            t.Check("État initial Created/Unpublished", created.Value!.Lifecycle == ReportLifecycleState.Created
                && created.Value!.PublicationStatus == PublicationStatus.Unpublished);
            t.Check("État Vide tant que non enrichi", created.Value!.IsEmpty);

            // Idempotence : une seconde réaction ne recrée pas.
            var again = ctx.Module.Reports.AutoCreateOnMissionProvisioned("M-2026-014", ConfidentialityLevel.PublicInternal);
            t.Check("Auto-création idempotente", again.Success && again.Value!.ReportId == created.Value!.ReportId);
        }

        // Scenario: Enrichir un Mission Report auto-créé (P03 autorisé).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var result = ctx.Module.Reports.Enrich(p03, ValidCommand("M-2026-014", ctx));

            t.Check("Report enrichi", result.Success);
            t.Check("Passe en Enriched (R-REP-01)", result.Value!.Lifecycle == ReportLifecycleState.Enriched);
            t.Check("Reste Unpublished (publication réservée admins)", result.Value!.PublicationStatus == PublicationStatus.Unpublished);
            t.Check("Enrichissement journalisé avec transition", ctx.Audit.Has("MissionReportEnriched", "Recorded")
                && ctx.Audit.HasDetail("Created->Enriched"));
        }

        // Scenario: Décrire les personnes sans nominatif (catégorie/titre/organisation).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var people = new[] { new PersonDescriptorInput("Invité externe", "Ambassadeur", "Ministère des affaires étrangères") };
            var result = ctx.Module.Reports.Enrich(p03, ValidCommand("M-2026-014", ctx, people));

            t.Check("Personne enregistrée par catégorie/titre/organisation", result.Success && result.Value!.PeopleCount == 1);
        }

        // Scenario: Rejet d'un champ nominatif PII (abuse) — aucun champ nom/prénom n'existe.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            // Tentative de « glisser » un nominatif : payload sans catégorie/titre/organisation structurés.
            var nominative = new[] { new PersonDescriptorInput(Category: "", Title: "", Organisation: "") };
            var result = ctx.Module.Reports.Enrich(p03, ValidCommand("M-2026-014", ctx, nominative));

            t.Check("Descripteur nominatif/incomplet rejeté (minimisation RGPD, SEC-REQ-14)", result.Failure == FailureKind.Validation);
            t.Check("Champ personne signalé", result.Field!.StartsWith("person."));
        }

        // Scenario: Country manquant rejeté (validation).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var cmd = ValidCommand("M-2026-014", ctx) with { Country = "  " };
            var result = ctx.Module.Reports.Enrich(p03, cmd);
            t.Check("Country obligatoire rejeté", result.Failure == FailureKind.Validation && result.Field == "country");
        }

        // Scenario: Enrichissement non autorisé — rôle non P03 (abuse).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.MissionAccess.Authorize(p05.ProfileId, "M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var result = ctx.Module.Reports.Enrich(p05, ValidCommand("M-2026-014", ctx));
            t.Check("Rôle non P03 → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (UnauthorizedEnrich)", ctx.Audit.HasSecurityEvent("UnauthorizedEnrich"));
        }

        // Scenario: Enrichissement non autorisé sur la mission (abuse).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG); // P03 mais non autorisé sur la mission
            ctx.SeedReport("REP-014", "M-2026-014");

            var result = ctx.Module.Reports.Enrich(p03, ValidCommand("M-2026-014", ctx));
            t.Check("Non autorisé sur la mission → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (MissionAccessDenied)", ctx.Audit.HasSecurityEvent("MissionAccessDenied"));
        }

        // Scenario: État Vide (report auto-créé mais non encore enrichi).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var view = ctx.Module.Reports.GetByMission(p03, "M-2026-014");
            t.Check("État Vide explicite", view.Success && view.Value!.IsEmpty);
        }

        // Scenario: État Erreur avec reprise (sauvegarde indisponible).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");
            ctx.ReportStore.SimulateUnavailable = true;

            var result = ctx.Module.Reports.Enrich(p03, ValidCommand("M-2026-014", ctx));
            t.Check("Sauvegarde indisponible → état Erreur (reprise)", result.Failure == FailureKind.Unavailable);
        }
    }
}

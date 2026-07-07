using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>US-072 — Publier / dépublier un Mission Report (admins uniquement) [INTÉGRATION inter-BC : BC-08].</summary>
public static class Us072PublishReportTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-072 — Publier / dépublier un Mission Report (P07 uniquement)");

        // Scenario: Un admin publie un Mission Report enrichi.
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            ctx.SeedEnrichedReport("R-2026-014", "M-2026-014");

            var result = ctx.Module.Reports.Publish(p07, "R-2026-014");

            t.Check("Report passe en Published", result.Success && result.Value!.PublicationStatus == PublicationStatus.Published);
            t.Check("Acteur de publication tracé", result.Value!.PublishedBy == p07.ProfileId);
            t.Check("Publication journalisée (acteur, transition, horodatage)", ctx.Audit.Has("MissionReportPublished", "Recorded")
                && ctx.Audit.HasDetail("Unpublished->Published"));
        }

        // Scenario: Un admin dépublie un Mission Report (réversible, retrait org-wide immédiat).
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            ctx.SeedEnrichedReport("R-2026-014", "M-2026-014");
            ctx.Module.Reports.Publish(p07, "R-2026-014");

            var result = ctx.Module.Reports.Unpublish(p07, "R-2026-014");

            t.Check("Report repasse Unpublished", result.Success && result.Value!.PublicationStatus == PublicationStatus.Unpublished);
            t.Check("Dépublication journalisée", ctx.Audit.Has("MissionReportUnpublished", "Recorded")
                && ctx.Audit.HasDetail("Published->Unpublished"));
        }

        // Scenario: Un non-admin tente de publier (abuse AB-05).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedEnrichedReport("R-2026-014", "M-2026-014");

            var result = ctx.Module.Reports.Publish(p03, "R-2026-014");

            t.Check("Non-admin → refus serveur (SEC-REQ-09)", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (UnauthorizedPublication)", ctx.Audit.HasSecurityEvent("UnauthorizedPublication"));
            ctx.ReportStore.TryGet(ReportId.Of("R-2026-014"), out var unchanged);
            t.Check("Statut inchangé (reste Unpublished)", unchanged.PublicationStatus == PublicationStatus.Unpublished);
        }

        // Scenario: Visibilité org-wide conditionnée à Published (R-REP-02) — via Knowledge Centre.
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            var reader = TestContext.Profile(Role.P03_DSG); // utilisateur org-wide habilité
            ctx.SeedEnrichedReport("R-2026-014", "M-2026-014");
            ctx.SeedReportEntry("KCE-014", "Rapport sommet bilatéral", "R-2026-014", "M-2026-014");

            var before = ctx.Module.KnowledgeCentre.Browse(reader);
            t.Check("Report Unpublished non visible org-wide", before.Success && before.Value!.TotalVisible == 0);

            ctx.Module.Reports.Publish(p07, "R-2026-014");
            var after = ctx.Module.KnowledgeCentre.Browse(reader);
            t.Check("Après publication → visible org-wide", after.Success && after.Value!.TotalVisible == 1);
        }

        // Scenario: État Permission refusée — actions non offertes hors P07 (le service refuse serveur).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.SeedEnrichedReport("R-2026-014", "M-2026-014");

            var result = ctx.Module.Reports.Unpublish(p05, "R-2026-014");
            t.Check("Dépublication refusée pour non-P07", result.Failure == FailureKind.Forbidden);
        }

        // Scenario: Transition invalide — publier un report non enrichi (Created) → Conflict.
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            ctx.SeedReport("R-2026-020", "M-2026-020"); // Created, non enrichi

            var result = ctx.Module.Reports.Publish(p07, "R-2026-020");
            t.Check("Publier un report non enrichi → Conflict", result.Failure == FailureKind.Conflict);
        }

        // Scenario: État Erreur avec reprise (échec de transition côté serveur).
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            ctx.SeedEnrichedReport("R-2026-014", "M-2026-014");
            ctx.ReportStore.SimulateUnavailable = true;

            var result = ctx.Module.Reports.Publish(p07, "R-2026-014");
            t.Check("Transition échoue → état Erreur (reprise sans état incohérent)", result.Failure == FailureKind.Unavailable);
        }
    }
}

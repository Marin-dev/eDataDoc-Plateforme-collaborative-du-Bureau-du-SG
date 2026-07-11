using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Tests.Tests;

/// <summary>US-073 — Archiver une mission (archive préservante, source of record).</summary>
public static class Us073ArchiveTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-073 — Archiver une mission (archive préservante)");

        // Scenario: Archiver une mission exécutée avec Report (P03 autorisé).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.Archival.Executed("M-2026-014", ConfidentialityLevel.Confidential, "FD-1", "FD-2");
            ctx.SeedReport("REP-014", "M-2026-014", ConfidentialityLevel.Confidential);

            var result = ctx.Module.Archiving.Archive(p03, "M-2026-014");

            t.Check("Archive préservante créée (source of record)", result.Success);
            t.Check("Classification préservée (C2)", result.Value!.Confidentiality == ConfidentialityLevel.Confidential);
            t.Check("Lien calendaire redirigé vers l'archive (R-MIS-03)", result.Value!.CalendarLinkRedirected
                && ctx.Calendar.Redirected.Any(r => r.Mission == "M-2026-014"));
            t.Check("Rétention 10 ans appliquée (DEC-0022)", result.Value!.RetentionYears == 10);
            t.Check("Archivage journalisé", ctx.Audit.Has("MissionArchived", "Recorded"));
        }

        // Scenario: Archivage bloqué si mission non Executed (abuse).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-021");
            ctx.Archival.NotExecuted("M-2026-021");
            ctx.SeedReport("REP-021", "M-2026-021");

            var result = ctx.Module.Archiving.Archive(p03, "M-2026-021");

            t.Check("Archivage bloqué (non Executed, R-ARC-01)", result.Failure == FailureKind.Conflict);
            t.Check("Blocage journalisé (MissionNotExecuted)", ctx.Audit.HasSecurityEvent("MissionNotExecuted"));
        }

        // Scenario: Archivage bloqué si Mission Report absent (abuse).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-022");
            ctx.Archival.Executed("M-2026-022"); // Executed mais AUCUN report seedé

            var result = ctx.Module.Archiving.Archive(p03, "M-2026-022");

            t.Check("Archivage bloqué (report absent, R-ARC-01)", result.Failure == FailureKind.Conflict);
            t.Check("Blocage journalisé (MissionReportMissing)", ctx.Audit.HasSecurityEvent("MissionReportMissing"));
        }

        // Scenario: Immuabilité de l'archive (abuse) — toute tentative de modification refusée + journalisée.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.Archival.Executed("M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");
            var archived = ctx.Module.Archiving.Archive(p03, "M-2026-014");

            var modify = ctx.Module.Archiving.AttemptModify(p03, archived.Value!.ArchiveId);
            t.Check("Modification d'une archive refusée (R-ARC-02)", modify.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée (ArchiveImmutable)", ctx.Audit.HasSecurityEvent("ArchiveImmutable"));

            // Ré-archivage de la même mission refusé (une mission ne s'archive qu'une fois).
            var again = ctx.Module.Archiving.Archive(p03, "M-2026-014");
            t.Check("Ré-archivage refusé (déjà archivée)", again.Failure == FailureKind.Conflict);
        }

        // Scenario: État Permission refusée — rôle non habilité (P05).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.MissionAccess.Authorize(p05.ProfileId, "M-2026-014");
            ctx.Archival.Executed("M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var result = ctx.Module.Archiving.Archive(p05, "M-2026-014");
            t.Check("Rôle non habilité (P05) → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (UnauthorizedArchive)", ctx.Audit.HasSecurityEvent("UnauthorizedArchive"));
        }

        // Scenario: P07 (Admin DataDoc) peut archiver.
        {
            var ctx = new TestContext();
            var p07 = TestContext.Profile(Role.P07_Admin);
            ctx.MissionAccess.Authorize(p07.ProfileId, "M-2026-014");
            ctx.Archival.Executed("M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var result = ctx.Module.Archiving.Archive(p07, "M-2026-014");
            t.Check("P07 autorisé à archiver", result.Success);
        }

        // Scenario: Non autorisé sur la mission (P03 sans autorisation mission).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.Archival.Executed("M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var result = ctx.Module.Archiving.Archive(p03, "M-2026-014");
            t.Check("Non autorisé sur la mission → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé (MissionAccessDenied)", ctx.Audit.HasSecurityEvent("MissionAccessDenied"));
        }

        // Scenario: IsArchived — statut d'archivage lu par l'écran de clôture (avant / après archivage).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.Archival.Executed("M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");

            var before = ctx.Module.Archiving.IsArchived(p03, "M-2026-014");
            t.Check("IsArchived = false avant archivage", before.Success && before.Value == false);

            ctx.Module.Archiving.Archive(p03, "M-2026-014");
            var after = ctx.Module.Archiving.IsArchived(p03, "M-2026-014");
            t.Check("IsArchived = true après archivage", after.Success && after.Value);

            // Non autorisé sur la mission → refus NEUTRE (aucune fuite d'existence).
            var p05 = TestContext.Profile(Role.P05_Support); // non autorisé sur la mission
            var denied = ctx.Module.Archiving.IsArchived(p05, "M-2026-014");
            t.Check("IsArchived refusé si non autorisé sur la mission", denied.Failure == FailureKind.Forbidden);
        }

        // Scenario: État Erreur avec reprise (sauvegarde indisponible) — aucune archive partielle.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.MissionAccess.Authorize(p03.ProfileId, "M-2026-014");
            ctx.Archival.Executed("M-2026-014");
            ctx.SeedReport("REP-014", "M-2026-014");
            ctx.ArchiveStore.SimulateUnavailable = true;

            var result = ctx.Module.Archiving.Archive(p03, "M-2026-014");
            t.Check("Sauvegarde indisponible → état Erreur", result.Failure == FailureKind.Unavailable);
            t.Check("Aucune archive partielle créée", !ctx.ArchiveStore.ExistsForMission(MissionRef.Of("M-2026-014")));
        }
    }
}

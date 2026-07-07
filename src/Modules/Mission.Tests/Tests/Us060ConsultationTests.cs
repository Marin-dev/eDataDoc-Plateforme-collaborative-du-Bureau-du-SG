using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Tests.Tests;

/// <summary>US-060 — Consultation mobile des matériaux finaux de mission [INTÉGRATION inter-BC : BC-08].</summary>
public static class Us060ConsultationTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-060 — Consultation mobile des matériaux finaux");

        // Scenario: Le SGL consulte les matériaux finaux d'une mission autorisée.
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-014", "ENG-14", ConfidentialityLevel.Confidential, MissionLifecycleStatus.Delivered,
                withPackage: true, finalDocs: new[] { "FD-1" });
            ctx.AccessPolicy.Authorize(p01.ProfileId, "M-2026-014");
            ctx.Previews.SetPreview("M-2026-014", "FD-1", sourceOfTruth: true);

            var list = ctx.Module.Consultation.ListReadyMissions(p01);
            t.Check("La mission livrée autorisée apparaît (1 tap)", list.Value!.Any(m => m.MissionId == "M-2026-014"));

            var open = ctx.Module.Consultation.OpenFinalDocument(p01, "M-2026-014", "FD-1");
            t.Check("Aperçu du Final Document affiché in-app", open.Success);
            t.Check("Rendu in-app (aucune sortie de données, G0 q8)", open.Value!.InAppPreviewUri.StartsWith("inapp://"));
            t.Check("Version faisant foi", open.Value!.IsCurrentSourceOfTruth);
            t.Check("Consultation journalisée", ctx.Audit.Has("FinalDocumentConsulted", "Permitted"));
        }

        // Scenario: Accès refusé à une mission non autorisée (abuse, non-divulgation).
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-099", "ENG-99", ConfidentialityLevel.HighlyConfidential, MissionLifecycleStatus.Delivered,
                withPackage: true, finalDocs: new[] { "FD-9" });
            ctx.Previews.SetPreview("M-2026-099", "FD-9", sourceOfTruth: true);
            // NB : P01 n'est PAS autorisé sur cette mission.

            var open = ctx.Module.Consultation.OpenFinalDocument(p01, "M-2026-099", "FD-9");
            t.Check("Serveur refuse l'accès", open.Failure == FailureKind.NotFound);
            t.Check("Existence non révélée (NotFound neutre)", open.Value is null);
            t.Check("Refus journalisé", ctx.Audit.HasSecurityEvent("UnauthorizedMissionAccess"));

            var list = ctx.Module.Consultation.ListReadyMissions(p01);
            t.Check("La mission non autorisée n'apparaît pas dans la liste", list.Value!.All(m => m.MissionId != "M-2026-099"));
        }

        // Scenario: En attente d'approbation — un package non livré n'expose jamais son contenu (R-MIS-02 / R-SGN-01).
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-030", "ENG-30", ConfidentialityLevel.Confidential, MissionLifecycleStatus.AwaitingSignOff,
                withPackage: true, finalDocs: new[] { "FD-30" });
            ctx.AccessPolicy.Authorize(p01.ProfileId, "M-2026-030");
            ctx.Previews.SetPreview("M-2026-030", "FD-30", sourceOfTruth: true);

            var list = ctx.Module.Consultation.ListReadyMissions(p01);
            t.Check("Mission en attente d'approbation non listée (R-MIS-02)", list.Value!.All(m => m.MissionId != "M-2026-030"));

            var open = ctx.Module.Consultation.OpenFinalDocument(p01, "M-2026-030", "FD-30");
            t.Check("Contenu non ouvrable tant que non livré", open.Failure == FailureKind.NotFound);
        }

        // Scenario: Abuse - énumération d'ID de document inexistant.
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-040", "ENG-40", ConfidentialityLevel.Confidential, MissionLifecycleStatus.Delivered,
                withPackage: true, finalDocs: new[] { "FD-40" });
            ctx.AccessPolicy.Authorize(p01.ProfileId, "M-2026-040");
            ctx.Previews.SetPreview("M-2026-040", "FD-40", sourceOfTruth: true);

            var open = ctx.Module.Consultation.OpenFinalDocument(p01, "M-2026-040", "FD-DOES-NOT-EXIST");
            t.Check("ID de document non présent dans le package → NotFound", open.Failure == FailureKind.NotFound);
        }

        // Scenario: État Vide (aucun package prêt).
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.SeedWorkspace("M-2026-021", "ENG-21", ConfidentialityLevel.Confidential, MissionLifecycleStatus.InPreparation);
            ctx.AccessPolicy.Authorize(p01.ProfileId, "M-2026-021");

            var list = ctx.Module.Consultation.ListReadyMissions(p01);
            t.Check("État Vide : aucune mission prête à consulter", list.Success && list.Value!.Count == 0);
        }

        // Scenario: État Erreur avec reprise (référentiel indisponible).
        {
            var ctx = new TestContext();
            var p01 = TestContext.Profile(Role.P01_SGL);
            ctx.Store.SimulateReadUnavailable = true;

            var list = ctx.Module.Consultation.ListReadyMissions(p01);
            t.Check("Référentiel indisponible → état Erreur (reprise)", list.Failure == FailureKind.Unavailable);
        }
    }
}

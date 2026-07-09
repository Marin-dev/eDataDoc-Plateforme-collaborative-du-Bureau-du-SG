using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Tests.Tests;

/// <summary>US-020 — Créer une mission et son workspace en moins de 30 s [INTÉGRATION inter-BC : BC-01].</summary>
public static class Us020ProvisioningTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-020 — Créer une mission et son workspace");

        // Scenario: Provisioning nominal (P03, engagement Approved) — workspace + report auto-créé + réunions.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.Engagements.Approve("ENG-0001", ConfidentialityLevel.Confidential, "MTG-1", "MTG-2");

            var result = ctx.Module.Provisioning.Provision(p03, new ProvisionMissionCommand { EngagementId = "ENG-0001" });

            t.Check("Provisioning réussi", result.Success);
            t.Check("Mission à l'état Provisioned", result.Value!.Status == MissionLifecycleStatus.Provisioned);
            t.Check("Mission Report auto-créé (R-REP-01)", !string.IsNullOrEmpty(result.Value!.ReportRef));

            ctx.Store.TryGet(MissionId.Of(result.Value!.MissionId), out var w);
            t.Check("Classification héritée de l'engagement (BC-08)", w.Confidentiality == ConfidentialityLevel.Confidential);
            t.Check("Réunions rattachées (référencées)", w.MeetingRefs.Count == 2);
            t.Check("Report en état Created/Unpublished", w.ReportState == MissionReportState.Created);
            t.Check("Provisioning journalisé (R-MIS-05)", ctx.Audit.Has("MissionWorkspaceProvisioned", "Recorded"));
            // ADR-037 (R-MTG-03) : la propagation des réunions engagement → mission est DÉCLENCHÉE au provisioning.
            t.Check("Propagation des réunions déclenchée (R-MTG-03)", ctx.MeetingPropagation.Propagated("ENG-0001"));
            t.Check("Propagation vers la mission créée", ctx.MeetingPropagation.Calls.Any(c => c.MissionId == result.Value!.MissionId));
        }

        // Scenario: Abuse - création sans engagement Approved (R-ENG-04).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.Engagements.NotApproved("ENG-PENDING");

            var result = ctx.Module.Provisioning.Provision(p03, new ProvisionMissionCommand { EngagementId = "ENG-PENDING" });

            t.Check("Création bloquée côté serveur (R-ENG-04)", result.Failure == FailureKind.Forbidden);
            t.Check("Message explicite : engagement à approuver", result.Message!.Contains("approuvé"));
            t.Check("Tentative journalisée", ctx.Audit.HasSecurityEvent("EngagementNotApproved"));
            t.Check("Aucun workspace créé", ctx.Store.All().Count == 0);
        }

        // Scenario: Abuse - engagement inconnu (non-divulgation, aucun contexte).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);

            var result = ctx.Module.Provisioning.Provision(p05, new ProvisionMissionCommand { EngagementId = "ENG-UNKNOWN" });

            t.Check("Engagement inconnu → refus (aucun workspace)", result.Failure == FailureKind.Forbidden && ctx.Store.All().Count == 0);
        }

        // Scenario: État Erreur sans workspace orphelin (échec de sauvegarde en cours de provisioning).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.Engagements.Approve("ENG-0002", ConfidentialityLevel.PublicInternal);
            ctx.Store.SimulateUnavailable = true;

            var result = ctx.Module.Provisioning.Provision(p05, new ProvisionMissionCommand { EngagementId = "ENG-0002" });

            t.Check("Échec de provisioning → état Erreur (reprise)", result.Failure == FailureKind.Unavailable);
            ctx.Store.SimulateUnavailable = false;
            t.Check("Aucun workspace partiel/orphelin ne subsiste", ctx.Store.All().Count == 0);
        }

        // Scenario: Limitation anti-création massive (SEC-REQ-27).
        {
            var ctx = new TestContext(provisioningLimit: 2);
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.Engagements.Approve("ENG-A", ConfidentialityLevel.PublicInternal);
            ctx.Engagements.Approve("ENG-B", ConfidentialityLevel.PublicInternal);
            ctx.Engagements.Approve("ENG-C", ConfidentialityLevel.PublicInternal);

            var r1 = ctx.Module.Provisioning.Provision(p03, new ProvisionMissionCommand { EngagementId = "ENG-A" });
            var r2 = ctx.Module.Provisioning.Provision(p03, new ProvisionMissionCommand { EngagementId = "ENG-B" });
            var r3 = ctx.Module.Provisioning.Provision(p03, new ProvisionMissionCommand { EngagementId = "ENG-C" });

            t.Check("Créations sous le seuil acceptées", r1.Success && r2.Success);
            t.Check("Création au-delà du seuil rejetée (429)", r3.Failure == FailureKind.RateLimited);
            t.Check("Limitation journalisée", ctx.Audit.HasSecurityEvent("ProvisioningRateLimited"));
        }

        // Scenario: Autorisation - rôle non habilité (P06).
        {
            var ctx = new TestContext();
            var p06 = TestContext.Profile(Role.P06_MissionHRFinance);
            ctx.Engagements.Approve("ENG-0003", ConfidentialityLevel.PublicInternal);

            var result = ctx.Module.Provisioning.Provision(p06, new ProvisionMissionCommand { EngagementId = "ENG-0003" });

            t.Check("Rôle non habilité → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée", ctx.Audit.HasSecurityEvent("UnauthorizedProvisioning"));
            t.Check("Aucun workspace créé", ctx.Store.All().Count == 0);
        }

        // Scenario: Association 1:1 - une mission existe déjà pour cet engagement.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.Engagements.Approve("ENG-DUP", ConfidentialityLevel.PublicInternal);

            var r1 = ctx.Module.Provisioning.Provision(p03, new ProvisionMissionCommand { EngagementId = "ENG-DUP" });
            var r2 = ctx.Module.Provisioning.Provision(p03, new ProvisionMissionCommand { EngagementId = "ENG-DUP" });

            t.Check("Première création réussie", r1.Success);
            t.Check("Doublon refusé (Conflict, association 1:1)", r2.Failure == FailureKind.Conflict);
            t.Check("Un seul workspace committé", ctx.Store.All().Count == 1);
        }
    }
}

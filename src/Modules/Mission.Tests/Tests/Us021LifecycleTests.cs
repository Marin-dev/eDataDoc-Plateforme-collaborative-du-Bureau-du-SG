using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Tests.Tests;

/// <summary>US-021 — Piloter le cycle de vie d'une mission.</summary>
public static class Us021LifecycleTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-021 — Piloter le cycle de vie d'une mission");

        // Scenario: Lecture nominale du statut d'avancement (P03).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-1", "ENG-1", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation,
                inputRequests: new[] { "REQ-1" });

            var result = ctx.Module.Workspace.GetWorkspace(p03, "MIS-1");

            t.Check("Lecture réussie", result.Success);
            t.Check("Statut lisible = InPreparation", result.Value!.Status == MissionLifecycleStatus.InPreparation);
            t.Check("Réunions/demandes/documents rattachés accessibles", result.Value!.InputRequestCount == 1);
        }

        // Scenario: Transition guidée légale (AwaitingSignOff -> SignedOff -> Delivered).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-2", "ENG-2", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.SignedOff);

            var result = ctx.Module.Workspace.Transition(p03, "MIS-2", MissionLifecycleStatus.Delivered);

            t.Check("Transition vers Delivered acceptée (R-MIS-02 satisfait)", result.Success && result.Value == MissionLifecycleStatus.Delivered);
            t.Check("Transition journalisée (R-MIS-05 / SEC-REQ-15)", ctx.Audit.Has("MissionStatusChanged", "Recorded"));
            t.Check("Journal indique de quel état vers quel état", ctx.Audit.HasDetail("SignedOff->Delivered"));
        }

        // ── US-052 (garde de transmission) : la transition SignedOff → Delivered APPELLE la garde ────────────
        // Le service ne se contente PAS d'un contrôle de statut : il consulte IMissionTransmissionGuard AVANT
        // de livrer au SG. Ces scénarios verrouillent le CÂBLAGE (garde appelée + verdict respecté) ; le chemin
        // réel avec la garde BC-05 réelle (piège v1/v2) est couvert par le test d'intégration host Us052.

        // Scenario: garde APPELÉE et transmission BLOQUÉE → Delivered refusé (Conflict), statut inchangé, journalisé.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-52a", "ENG-52a", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.SignedOff);
            ctx.TransmissionGuard.Verdict = MissionTransmissionVerdict.Block(MissionTransmissionVerdict.VersionNotApproved);

            var result = ctx.Module.Workspace.Transition(p03, "MIS-52a", MissionLifecycleStatus.Delivered);

            t.Check("Garde de transmission APPELÉE avant Delivered", ctx.TransmissionGuard.CheckCount == 1);
            t.Check("Transmission bloquée → refus Conflict (R-SGN-01)", result.Failure == FailureKind.Conflict);
            t.Check("Refus de transmission journalisé", ctx.Audit.HasSecurityEvent("TransmissionBlocked"));
            ctx.Store.TryGet(MissionId.Of("MIS-52a"), out var w);
            t.Check("Statut inchangé (reste SignedOff, pas de livraison)", w.Status == MissionLifecycleStatus.SignedOff);
        }

        // Scenario: garde APPELÉE et transmission AUTORISÉE (version exacte approuvée) → Delivered accepté.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-52b", "ENG-52b", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.SignedOff);
            ctx.TransmissionGuard.Verdict = MissionTransmissionVerdict.Allow();

            var result = ctx.Module.Workspace.Transition(p03, "MIS-52b", MissionLifecycleStatus.Delivered);

            t.Check("Garde APPELÉE (version exacte approuvée)", ctx.TransmissionGuard.CheckCount == 1);
            t.Check("Transmission autorisée → Delivered accepté", result.Success && result.Value == MissionLifecycleStatus.Delivered);
        }

        // Scenario: garde NON appelée pour une transition qui n'est PAS la mise à disposition du SG.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-52c", "ENG-52c", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.PackageAssembled);

            ctx.Module.Workspace.Transition(p03, "MIS-52c", MissionLifecycleStatus.AwaitingSignOff);

            t.Check("Garde de transmission NON appelée hors SignedOff → Delivered", ctx.TransmissionGuard.CheckCount == 0);
        }

        // Scenario: Abuse - transition interdite Delivered sans SignedOff (R-MIS-02).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-3", "ENG-3", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.PackageAssembled);

            var result = ctx.Module.Workspace.Transition(p03, "MIS-3", MissionLifecycleStatus.Delivered);

            t.Check("Transition refusée côté serveur", !result.Success);
            t.Check("Garde non satisfaite expliquée", result.Field == "transition");
            t.Check("Tentative journalisée (transition illégale)", ctx.Audit.HasSecurityEvent("IllegalTransition"));
            ctx.Store.TryGet(MissionId.Of("MIS-3"), out var w);
            t.Check("Statut inchangé (reste PackageAssembled)", w.Status == MissionLifecycleStatus.PackageAssembled);
        }

        // ── R-MIS-06 (IM8/W3) : verrouillage des transitions aux ARTEFACTS ──────────────────────────────────
        // Le cycle de vie ne doit plus « avancer sans livrable » : marquer le package assemblé exige un document
        // assemblé, et lancer le sign-off exige une version soumise (matérialisés par le Mission Package).

        // Scenario: InPreparation → PackageAssembled SANS package assemblé → refus explicite (Conflict 409).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            // InPreparation < PackageAssembled : SeedWorkspace n'auto-provisionne PAS de package ici.
            ctx.SeedWorkspace("MIS-A1", "ENG-A1", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);

            var result = ctx.Module.Workspace.Transition(p03, "MIS-A1", MissionLifecycleStatus.PackageAssembled);

            t.Check("Marquer le package assemblé sans document → Conflict (R-MIS-06)", result.Failure == FailureKind.Conflict);
            t.Check("Artefact manquant journalisé", ctx.Audit.HasSecurityEvent("MissingArtifact"));
            ctx.Store.TryGet(MissionId.Of("MIS-A1"), out var w1);
            t.Check("Statut inchangé (reste InPreparation)", w1.Status == MissionLifecycleStatus.InPreparation);
        }

        // Scenario: InPreparation → PackageAssembled AVEC package assemblé → accepté.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-A2", "ENG-A2", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation,
                withPackage: true, finalDocs: new[] { "FD-A2" });

            var result = ctx.Module.Workspace.Transition(p03, "MIS-A2", MissionLifecycleStatus.PackageAssembled);

            t.Check("Package présent → transition acceptée (R-MIS-06 satisfait)",
                result.Success && result.Value == MissionLifecycleStatus.PackageAssembled);
        }

        // Scenario: PackageAssembled → AwaitingSignOff SANS package (état incohérent réhydraté) → Conflict.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            // Réhydratation directe à PackageAssembled AVEC package null (contourne la traversée légale) :
            // vérifie la défense en profondeur du lancement de sign-off sans version soumise.
            ctx.Store.Save(MissionWorkspace.Rehydrate(
                MissionId.Of("MIS-A3"), EngagementRef.Of("ENG-A3"), ConfidentialityLevel.PublicInternal,
                MissionLifecycleStatus.PackageAssembled, "REP-A3", MissionReportState.Created,
                package: null, logistics: Array.Empty<LogisticsItem>(),
                meetingRefs: Array.Empty<string>(), inputRequestRefs: Array.Empty<string>()));

            var result = ctx.Module.Workspace.Transition(p03, "MIS-A3", MissionLifecycleStatus.AwaitingSignOff);

            t.Check("Lancer le sign-off sans version soumise → Conflict (R-MIS-06)", result.Failure == FailureKind.Conflict);
            ctx.Store.TryGet(MissionId.Of("MIS-A3"), out var w3);
            t.Check("Statut inchangé (reste PackageAssembled)", w3.Status == MissionLifecycleStatus.PackageAssembled);
        }

        // Scenario: Abuse - Archived sans Report renseigné (R-MIS-03).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            // Mission exécutée puis outcomes captés, MAIS report non renseigné.
            ctx.SeedWorkspace("MIS-4", "ENG-4", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.OutcomesCaptured,
                reportPopulated: false);

            var result = ctx.Module.Workspace.Transition(p03, "MIS-4", MissionLifecycleStatus.Archived);

            t.Check("Archivage refusé (report non renseigné, R-MIS-03)", !result.Success);
            t.Check("Refus journalisé", ctx.Audit.HasSecurityEvent("IllegalTransition"));
        }

        // Scenario (complément) : Archived autorisé si Executed + Report renseigné (R-MIS-03 satisfait).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-4b", "ENG-4b", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.OutcomesCaptured,
                reportPopulated: true);

            var result = ctx.Module.Workspace.Transition(p03, "MIS-4b", MissionLifecycleStatus.Archived);

            t.Check("Archivage accepté quand Executed + Report renseigné", result.Success && result.Value == MissionLifecycleStatus.Archived);
        }

        // Scenario: Autorisation - seul P03 transite (P05 refusé).
        {
            var ctx = new TestContext();
            var p05 = TestContext.Profile(Role.P05_Support);
            ctx.SeedWorkspace("MIS-5", "ENG-5", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.SignedOff);

            var result = ctx.Module.Workspace.Transition(p05, "MIS-5", MissionLifecycleStatus.Delivered);

            t.Check("Rôle non orchestrateur → refus serveur", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée", ctx.Audit.HasSecurityEvent("UnauthorizedTransition"));
        }

        // Scenario: Lecture cloisonnée - mission confidentielle non visible d'un rôle hors groupe (non-divulgation).
        {
            var ctx = new TestContext();
            var p04 = TestContext.Profile(Role.P04_DEPT);
            ctx.SeedWorkspace("MIS-6", "ENG-6", ConfidentialityLevel.HighlyConfidential, MissionLifecycleStatus.InPreparation);

            var result = ctx.Module.Workspace.GetWorkspace(p04, "MIS-6");

            t.Check("Non habilité → refus NEUTRE (NotFound, pas de fuite d'existence)", result.Failure == FailureKind.NotFound);
            t.Check("Tentative journalisée", ctx.Audit.HasSecurityEvent("UnauthorizedWorkspaceRead"));
        }

        // Scenario: État Vide - mission sans demande ni contribution.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-7", "ENG-7", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.Provisioned);

            var result = ctx.Module.Workspace.GetWorkspace(p03, "MIS-7");

            t.Check("État Vide explicite exposé", result.Success && result.Value!.IsEmpty);
        }

        // Scenario: État Erreur (service de lecture indisponible).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-8", "ENG-8", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);
            ctx.Store.SimulateReadUnavailable = true;

            var result = ctx.Module.Workspace.GetWorkspace(p03, "MIS-8");

            t.Check("Service indisponible → état Erreur (reprise)", result.Failure == FailureKind.Unavailable);
        }

        // ── Projection calendrier (T-046 dead-end) : ResolveReadableMissionId (US-010 → US-021) ──────────
        // Correctif du dead-end « Mission indisponible » : le calendrier navigue par MissionId canonique
        // quand une mission est provisionnée pour l'engagement ET lisible par le profil ; sinon repli honnête
        // (aucun lien de mission, aucune fuite d'existence). Ces scénarios verrouillent le cœur du correctif.

        // Scenario NOMINAL : ouverture par engagement — l'engagement d'une mission lisible résout son MissionId.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-C1", "ENG-C1", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.Executed);

            var missionId = ctx.Module.Workspace.ResolveReadableMissionId(p03, "ENG-C1");

            t.Check("Engagement d'une mission provisionnée → MissionId canonique (US-021, plus de dead-end)", missionId == "MIS-C1");
            t.Check("Projection SANS journalisation (aucune tentative d'accès enregistrée)", ctx.Audit.Entries.Count == 0);
        }

        // Scenario NÉGATIF (cloisonnement R-ACC-02) : profil NON habilité → aucun MissionId, aucune fuite.
        {
            var ctx = new TestContext();
            var p04 = TestContext.Profile(Role.P04_DEPT); // hors groupe de lecture workspace {P02,P03,P05}
            ctx.SeedWorkspace("MIS-C2", "ENG-C2", ConfidentialityLevel.HighlyConfidential, MissionLifecycleStatus.InPreparation);

            var missionId = ctx.Module.Workspace.ResolveReadableMissionId(p04, "ENG-C2");

            t.Check("Profil non habilité → aucun lien de mission (non-divulgation, R5)", missionId is null);
            t.Check("Aucune journalisation Denied pour une simple projection calendrier", !ctx.Audit.HasSecurityEvent("Unauthorized"));
        }

        // Scenario REPLI : engagement SANS mission provisionnée → null (la ligne route vers l'espace engagement).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            // Aucun workspace seedé pour "ENG-NONE".

            var missionId = ctx.Module.Workspace.ResolveReadableMissionId(p03, "ENG-NONE");

            t.Check("Engagement sans mission → null (pas de dead-end : repli vers l'engagement, R2)", missionId is null);
        }

        // Scenario DÉGRADÉ : store de lecture indisponible → null (le calendrier reste rendu, sans lien mission).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-C3", "ENG-C3", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);
            ctx.Store.SimulateReadUnavailable = true;

            var missionId = ctx.Module.Workspace.ResolveReadableMissionId(p03, "ENG-C3");

            t.Check("Store indisponible → null (dégradation gracieuse, jamais une exception qui casse le calendrier)", missionId is null);
        }

        // ── Rattachement demande d'inputs (T-050) : LinkInputRequest (intégration BC-03 → BC-02) ───────────
        // Correctif du défaut « zone Demandes d'inputs vide » : la création d'une demande dans BC-03 doit
        // référencer la demande dans le MissionWorkspace (compteur US-021). Ces scénarios verrouillent le
        // service de rattachement côté BC-02 : ajout effectif, idempotence, et no-op gracieux (mission
        // inconnue / identifiants vides) qui ne fait jamais échouer la création de la demande.

        // Scenario NOMINAL : MissionId valide → référence ajoutée (compteur « Demandes d'inputs » incrémenté).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-L1", "ENG-L1", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);

            var linked = ctx.Module.Workspace.LinkInputRequest("MIS-L1", "REQ-L1");
            var view = ctx.Module.Workspace.GetWorkspace(p03, "MIS-L1");

            t.Check("Rattachement réussi", linked.Success);
            t.Check("Référence ajoutée → compteur « Demandes d'inputs » = 1", view.Value!.InputRequestCount == 1);
            t.Check("Mission n'est plus « Vide »", !view.Value!.IsEmpty);
        }

        // Scenario IDEMPOTENCE : rattacher deux fois la même demande n'incrémente pas deux fois (dédup interne).
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-L2", "ENG-L2", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);

            ctx.Module.Workspace.LinkInputRequest("MIS-L2", "REQ-L2");
            ctx.Module.Workspace.LinkInputRequest("MIS-L2", "REQ-L2");
            var view = ctx.Module.Workspace.GetWorkspace(p03, "MIS-L2");

            t.Check("Rattachement idempotent → compteur reste = 1", view.Value!.InputRequestCount == 1);
        }

        // Scenario NO-OP GRACIEUX : mission NON provisionnée → succès sans effet (la création de demande ne
        // doit jamais échouer parce que le workspace n'existe pas encore).
        {
            var ctx = new TestContext();

            var linked = ctx.Module.Workspace.LinkInputRequest("MIS-UNKNOWN", "REQ-L3");

            t.Check("Mission inconnue → no-op gracieux (succès, aucun échec de création)", linked.Success);
            ctx.Store.TryGet(MissionId.Of("MIS-UNKNOWN"), out var absent);
            t.Check("Aucun workspace créé pour une mission inconnue", absent is null);
        }

        // Scenario MISSIONID VIDE : aucun update (no-op gracieux) même si une demande sans mission remonte ici.
        {
            var ctx = new TestContext();
            var p03 = TestContext.Profile(Role.P03_DSG);
            ctx.SeedWorkspace("MIS-L4", "ENG-L4", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);

            var emptyMission = ctx.Module.Workspace.LinkInputRequest("", "REQ-L4");
            var emptyRequest = ctx.Module.Workspace.LinkInputRequest("MIS-L4", "   ");
            var view = ctx.Module.Workspace.GetWorkspace(p03, "MIS-L4");

            t.Check("MissionId vide → no-op gracieux (succès)", emptyMission.Success);
            t.Check("RequestId vide → no-op gracieux (succès)", emptyRequest.Success);
            t.Check("Aucun rattachement effectué (compteur reste = 0)", view.Value!.InputRequestCount == 0);
        }

        // Scenario DÉGRADÉ : store indisponible à la lecture → état Erreur (la demande créée n'est pas perdue).
        {
            var ctx = new TestContext();
            ctx.SeedWorkspace("MIS-L5", "ENG-L5", ConfidentialityLevel.PublicInternal, MissionLifecycleStatus.InPreparation);
            ctx.Store.SimulateReadUnavailable = true;

            var linked = ctx.Module.Workspace.LinkInputRequest("MIS-L5", "REQ-L5");

            t.Check("Store indisponible → Unavailable (le compteur reste à rattraper, sans exception)", linked.Failure == FailureKind.Unavailable);
        }
    }
}

using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Tests.Tests;

/// <summary>
/// US-095 / ADR-036 — Request Calendar (surface entrante ParticipationRequest). Couvre : soumission nominale
/// (Pending, cloisonnement Direction), décision Approve/Decline (commentaire obligatoire au refus), immutabilité,
/// abuse (rôle non habilité décide), cloisonnement inter-Department (404 neutre + événement de sécurité),
/// XSS stocké inerte, état Vide, état Erreur (service indisponible).
/// </summary>
public static class Us095ParticipationTests
{
    private static AccessProfile Dept(string profileId, string department) =>
        new(profileId, Role.P04_DEPT, PermissionScope.ForDepartments(Department.Of(department)));

    private static AccessProfile P06(params string[] departments) =>
        new("P06", Role.P06_MissionHRFinance, PermissionScope.ForDepartments(departments.Select(Department.Of).ToArray()));

    private static SubmitParticipationRequestCommand Cmd(string subject = "Participation du SG", string? dept = null) => new()
    {
        Subject = subject,
        Justification = "Justification métier de la demande de participation.",
        TargetReference = "Forum économique régional",
        DepartmentCode = dept,
    };

    public static void Run(TestRunner t)
    {
        t.Section("US-095 — Request Calendar (demande de participation entrante)");

        // Scenario: Soumission nominale par un Department (P04) → Pending, apparaît dans « Mes demandes ».
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");

            var result = ctx.Module.ParticipationSubmission.Submit(p04a, Cmd());

            t.Check("Soumission acceptée", result.Success);
            t.Check("Créée à l'état Pending (R-PRQ-01)", result.Value!.Status == DecisionStatus.Pending);
            t.Check("Direction résolue serveur = DeptA (portée unique)", result.Value!.RequestingDepartment.Code == "DeptA");
            t.Check("Auteur résolu serveur", result.Value!.SubmittedByProfileId == "P04-A");
            t.Check("Horodatage serveur retenu (SEC-REQ-17)", result.Value!.SubmittedAtUtc == ctx.Clock.UtcNow);
            t.Check("Soumission journalisée (SEC-REQ-15)", ctx.Audit.Has("ParticipationRequestSubmitted", "Recorded"));

            var mine = ctx.Module.ParticipationReader.Mine(p04a);
            t.Check("Apparaît dans « Mes demandes »", mine.Success && mine.Value!.Count == 1);
            t.Check("Statut En attente listé", mine.Value![0].Status == DecisionStatus.Pending);
            t.Check("Décision null tant que Pending (rien à divulguer)", mine.Value![0].Decision is null);
        }

        // Scenario: État Vide — aucune demande.
        {
            var ctx = new TestContext();
            var mine = ctx.Module.ParticipationReader.Mine(Dept("P04-A", "DeptA"));
            t.Check("État Vide : liste vide sans erreur", mine.Success && mine.Value!.Count == 0);
        }

        // Scenario: Abuse — rôle non habilité (P04) tente de soumettre pour une Direction hors portée → 404 neutre.
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");
            var result = ctx.Module.ParticipationSubmission.Submit(p04a, Cmd(dept: "DeptB"));
            t.Check("Direction hors portée → refus NEUTRE (NotFound)", result.Failure == FailureKind.NotFound);
        }

        // Scenario: P06 multi-Directions sans code → 422 sur departmentCode.
        {
            var ctx = new TestContext();
            var p06 = P06("HR", "Finance", "Protocol");
            var result = ctx.Module.ParticipationSubmission.Submit(p06, Cmd());
            t.Check("Portée multi sans code → 422 champ departmentCode", result.Failure == FailureKind.Validation && result.Field == "departmentCode");

            var ok = ctx.Module.ParticipationSubmission.Submit(p06, Cmd(dept: "Finance"));
            t.Check("Code valide dans la portée → accepté", ok.Success && ok.Value!.RequestingDepartment.Code == "Finance");
        }

        // Scenario: Décision Approve nominale par un décideur habilité (P02).
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");
            var p02 = TestContext.Profile(Role.P02_SGM);
            var req = ctx.Module.ParticipationSubmission.Submit(p04a, Cmd()).Value!;

            var decision = ctx.Module.ParticipationDecisions.Decide(p02, new RecordParticipationDecisionCommand
            {
                ParticipationRequestId = req.Id.Value,
                Action = DecisionAction.Approve,
                Comment = "Participation confirmée.",
            });

            t.Check("Décision Approve acceptée", decision.Success);
            t.Check("Statut passe à Approved", decision.Value!.Status == DecisionStatus.Approved);
            t.Check("Décideur résolu serveur", decision.Value!.DecidedByProfileId == p02.ProfileId);
            t.Check("Décision journalisée (SEC-REQ-15)", ctx.Audit.Has("ParticipationDecisionRecorded", "Recorded"));

            // Transparence O1 : le commentaire est lisible par la Direction demandeuse.
            var detail = ctx.Module.ParticipationReader.Detail(p04a, req.Id.Value);
            t.Check("Demandeur lit la décision + commentaire", detail.Success && detail.Value!.Decision.Comment == "Participation confirmée.");
        }

        // Scenario: Décision Decline SANS commentaire → 422 sur le champ commentaire (R-PRQ-03).
        {
            var ctx = new TestContext();
            var req = ctx.Module.ParticipationSubmission.Submit(Dept("P04-A", "DeptA"), Cmd()).Value!;
            var p02 = TestContext.Profile(Role.P02_SGM);

            var decision = ctx.Module.ParticipationDecisions.Decide(p02, new RecordParticipationDecisionCommand
            {
                ParticipationRequestId = req.Id.Value,
                Action = DecisionAction.Decline,
                Comment = null,
            });

            t.Check("Refuser sans commentaire → refusé", !decision.Success);
            t.Check("Erreur de champ sur le commentaire", decision.Field == "comment");

            ctx.Module.ParticipationRequests.TryGet(req.Id, out var persisted);
            t.Check("État reste Pending après refus de validation", persisted.Status == DecisionStatus.Pending);
        }

        // Scenario: Immutabilité — une décision terminale n'est pas réécrite (R-PRQ-02).
        {
            var ctx = new TestContext();
            var req = ctx.Module.ParticipationSubmission.Submit(Dept("P04-A", "DeptA"), Cmd()).Value!;
            var p02 = TestContext.Profile(Role.P02_SGM);

            ctx.Module.ParticipationDecisions.Decide(p02, new RecordParticipationDecisionCommand
            { ParticipationRequestId = req.Id.Value, Action = DecisionAction.Approve, Comment = "ok" });
            var second = ctx.Module.ParticipationDecisions.Decide(p02, new RecordParticipationDecisionCommand
            { ParticipationRequestId = req.Id.Value, Action = DecisionAction.Decline, Comment = "changement" });

            t.Check("Redécider une décision terminale → refusé (immutabilité)", !second.Success);
            ctx.Module.ParticipationRequests.TryGet(req.Id, out var persisted);
            t.Check("La décision d'origine (Approved) est conservée", persisted.Status == DecisionStatus.Approved);
        }

        // Scenario: Abuse — un rôle non habilité (P04) tente de décider → 403, état reste Pending, journalisé.
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");
            var req = ctx.Module.ParticipationSubmission.Submit(p04a, Cmd()).Value!;

            var decision = ctx.Module.ParticipationDecisions.Decide(p04a, new RecordParticipationDecisionCommand
            { ParticipationRequestId = req.Id.Value, Action = DecisionAction.Approve, Comment = "tentative" });

            t.Check("Rôle non habilité → décision refusée serveur", decision.Failure == FailureKind.Forbidden);
            t.Check("Tentative journalisée comme événement de sécurité",
                ctx.Audit.HasSecurityEvent("UnauthorizedParticipationDecision"));
            ctx.Module.ParticipationRequests.TryGet(req.Id, out var persisted);
            t.Check("L'état de la demande reste Pending", persisted.Status == DecisionStatus.Pending);
        }

        // Scenario: Cloisonnement inter-Department (R-PRQ-04 / AB-01) — P04 DeptB ne voit ni ne consulte DeptA.
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");
            var p04b = Dept("P04-B", "DeptB");
            var req = ctx.Module.ParticipationSubmission.Submit(p04a, Cmd()).Value!;

            var mineB = ctx.Module.ParticipationReader.Mine(p04b);
            t.Check("DeptB ne LISTE pas la demande de DeptA", mineB.Success && mineB.Value!.Count == 0);

            var detailB = ctx.Module.ParticipationReader.Detail(p04b, req.Id.Value);
            t.Check("DeptB ne CONSULTE pas la demande de DeptA → 404 neutre", detailB.Failure == FailureKind.NotFound);
            t.Check("Tentative inter-Department journalisée (événement de sécurité)",
                ctx.Audit.HasSecurityEvent("UnauthorizedParticipationAccess"));
        }

        // Scenario: File entrante (Incoming) — réservée au décideur (P02) ; refusée à un demandeur (P04).
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");
            ctx.Module.ParticipationSubmission.Submit(p04a, Cmd());
            ctx.Module.ParticipationSubmission.Submit(Dept("P04-B", "DeptB"), Cmd());

            var incomingP02 = ctx.Module.ParticipationReader.Incoming(TestContext.Profile(Role.P02_SGM));
            t.Check("Décideur voit TOUTES les demandes entrantes", incomingP02.Success && incomingP02.Value!.Count == 2);
            t.Check("Direction émettrice renseignée sur /incoming", incomingP02.Value!.All(i => i.RequestingDepartment is not null));

            var incomingP04 = ctx.Module.ParticipationReader.Incoming(p04a);
            t.Check("Demandeur refusé sur /incoming (403)", incomingP04.Failure == FailureKind.Forbidden);
        }

        // Scenario (#13a) : « mes demandes » (/mine) est RÉSERVÉ aux contributeurs (P04/P06). Un décideur
        // (P02/P05), même à portée transverse couvrant Finance, est refusé par un 403 NEUTRE journalisé (pas de
        // fuite) — il utilise « demandes entrantes » (/incoming). Les contributeurs conservent leur file cloisonnée.
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");
            ctx.Module.ParticipationSubmission.Submit(p04a, Cmd());
            ctx.Module.ParticipationSubmission.Submit(P06("HR", "Finance"), Cmd(dept: "Finance"));

            // Décideurs (P02/P05) à portée transverse : refusés sur /mine malgré la couverture de Direction.
            var mineP02 = ctx.Module.ParticipationReader.Mine(TestContext.Profile(Role.P02_SGM));
            t.Check("P02 (décideur) sur /mine → 403 neutre", mineP02.Failure == FailureKind.Forbidden);
            var mineP05 = ctx.Module.ParticipationReader.Mine(TestContext.Profile(Role.P05_Support));
            t.Check("P05 (décideur) sur /mine → 403 neutre", mineP05.Failure == FailureKind.Forbidden);
            t.Check("Tentative /mine d'un non-contributeur journalisée (événement de sécurité)",
                ctx.Audit.HasSecurityEvent("Unauthorized"));

            // Contributeurs : /mine reste fonctionnel et cloisonné par Direction.
            var mineP04 = ctx.Module.ParticipationReader.Mine(p04a);
            t.Check("P04 (contributeur) sur /mine → ses demandes de Direction",
                mineP04.Success && mineP04.Value!.Count == 1);
            var mineP06 = ctx.Module.ParticipationReader.Mine(P06("HR", "Finance"));
            t.Check("P06 (contributeur) sur /mine → ses demandes couvertes",
                mineP06.Success && mineP06.Value!.Count == 1);
        }

        // Scenario: P05 (Support/Coordinator délégué) décide au même titre que P02 (SEC-REQ-05).
        {
            var ctx = new TestContext();
            var req = ctx.Module.ParticipationSubmission.Submit(Dept("P04-A", "DeptA"), Cmd()).Value!;
            var p05 = TestContext.Profile(Role.P05_Support);
            var decision = ctx.Module.ParticipationDecisions.Decide(p05, new RecordParticipationDecisionCommand
            { ParticipationRequestId = req.Id.Value, Action = DecisionAction.Approve, Comment = "Validé par le délégué." });
            t.Check("P05 délégué décide (Approved)", decision.Success && decision.Value!.Status == DecisionStatus.Approved);
        }

        // Scenario: Abuse — neutralisation XSS stocké dans la justification (SEC-REQ-19, ADR-013).
        {
            var ctx = new TestContext();
            var p04a = Dept("P04-A", "DeptA");
            var payload = "Budget <script>alert(1)</script> annexe";
            var req = ctx.Module.ParticipationSubmission.Submit(p04a, new SubmitParticipationRequestCommand
            {
                Subject = "Participation",
                Justification = payload,
                TargetReference = "Réunion",
            });
            t.Check("Soumission avec charge XSS acceptée (stockage brut/canonique)", req.Success);
            var detail = ctx.Module.ParticipationReader.Detail(p04a, req.Value!.Id.Value);
            // Stockage INERTE : la valeur est conservée telle quelle (échappement au SINK, jamais exécutée).
            t.Check("Charge stockée inerte (échappement au sink, ADR-013)", detail.Value!.Justification == payload);
        }

        // Scenario: État Erreur — service indisponible à l'écriture, l'état n'est pas modifié.
        {
            var ctx = new TestContext();
            var store = (InMemoryParticipationRequestStore)ctx.Module.ParticipationRequests;
            var p04a = Dept("P04-A", "DeptA");
            store.SimulateUnavailable = true;
            var result = ctx.Module.ParticipationSubmission.Submit(p04a, Cmd());
            t.Check("Service indisponible → état Erreur", result.Failure == FailureKind.Unavailable);
            store.SimulateUnavailable = false;
            var mine = ctx.Module.ParticipationReader.Mine(p04a);
            t.Check("Rien n'a été committé", mine.Success && mine.Value!.Count == 0);
        }
    }
}

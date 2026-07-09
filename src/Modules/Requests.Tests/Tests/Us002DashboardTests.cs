using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-002 — Tableau de bord d'accueil « Mes tâches / demandes » [int. BC-09].</summary>
public static class Us002DashboardTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-002 — Tableau de bord d'accueil (int. BC-09)");

        // Scenario: Affichage des demandes en attente / à traiter (projection BC-03 filtrée par droits).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Coordinator());
            t.Check("Tableau de bord chargé", board.Success);
            t.Check("Tâche BC-03 (demande en attente) présente",
                board.Value!.Any(i => i.Origin == "InputRequest" && i.Status == DerivedDraftStatus.Pending));
        }

        // Scenario: Classement « en retard » basé sur l'échéance serveur.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), ctx.Clock.UtcNow.AddDays(1), ConfidentialityLevel.PublicInternal, "DEPT-A");
            ctx.Clock.UtcNow = ctx.Clock.UtcNow.AddDays(3);
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Coordinator());
            t.Check("Demande non soumise après échéance → en retard", board.Value!.Single().Overdue);
        }

        // Scenario: Intégration BC-09 - une tâche issue des notifications apparaît (via le PORT).
        {
            var ctx = new TestContext();
            ctx.Notifications.Items.Add(new NotificationTaskItem(
                "NOTE-1", "Rappel: approbation en attente", Department: null,
                ConfidentialityLevel.PublicInternal, DueUtc: ctx.Clock.UtcNow.AddDays(1), Kind: "Approval"));
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Coordinator());
            t.Check("Tâche notification (BC-09) agrégée dans le tableau de bord",
                board.Value!.Any(i => i.Origin == "Notification" && i.SourceId == "NOTE-1"));
        }

        // Scenario négatif: Pas de fuite inter-Department (BC-03 ET BC-09 filtrés serveur).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            ctx.Notifications.Items.Add(new NotificationTaskItem(
                "NOTE-B", "Tâche Department B", Department.Of("DEPT-B"),
                ConfidentialityLevel.PublicInternal, DueUtc: null, Kind: "Request"));

            var scoped = new AccessProfile("P05-A", Role.P05_Support,
                PermissionScope.ForDepartments(Department.Of("DEPT-A")));
            var board = ctx.Module.Dashboard.MyTasks(scoped);

            t.Check("Aucune tâche BC-03 du Department B", board.Value!.All(i => i.DepartmentCode != "DEPT-B"));
            t.Check("Aucune tâche notification du Department B (cloisonnement serveur)",
                board.Value!.All(i => i.SourceId != "NOTE-B"));
        }

        // Scenario: État Vide guidant - aucune tâche dans mon périmètre.
        {
            var ctx = new TestContext();
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Coordinator());
            t.Check("Aucune tâche → état Vide (liste vide, pas de cul-de-sac)", board.Success && board.Value!.Count == 0);
        }

        // Scenario: État Erreur avec reprise - lecture de la projection échoue.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            ctx.RequestStore.SimulateReadUnavailable = true;
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Coordinator());
            t.Check("Projection indisponible → état Erreur", board.Failure == FailureKind.Unavailable);
        }

        // Scenario US-002 (correctif cohérence) : le CONTRIBUTEUR (P04) obtient bien sa Source 1 — SES demandes
        // d'inputs À TRAITER (drafts Pending) de SA Direction. L'accueil P04 promet « Les demandes d'inputs
        // adressées à votre Direction apparaissent ici » : la file n'est plus vide alors que le Request Centre
        // liste des demandes réelles. La Source 1 reste CLOISONNÉE (une demande d'une autre Direction n'apparaît pas).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A"); // demande adressée à la Direction DEPT-A
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-B"); // demande adressée à une AUTRE Direction (hors périmètre P04-A)
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Contributor("DEPT-A"));
            t.Check("Contributeur → succès (file d'accueil)", board.Success);
            t.Check("Contributeur → SA demande d'inputs (Source 1) présente",
                board.Value!.Any(i => i.Origin == "InputRequest" && i.DepartmentCode == "DEPT-A"
                    && i.Status == DerivedDraftStatus.Pending));
            t.Check("Contributeur → cloisonnement : aucune demande d'une autre Direction",
                board.Value!.All(i => i.DepartmentCode != "DEPT-B"));
        }

        // Scenario US-007: un rôle non-suivi (P04) VOIT bien ses tâches de notification (Source 2) —
        // c'est l'objet du correctif : la file « Mes tâches » n'est plus vide pour P02/P04/P06.
        {
            var ctx = new TestContext();
            ctx.Notifications.Items.Add(new NotificationTaskItem(
                "SGN-1", "Sign-off en attente", Department: null,
                ConfidentialityLevel.PublicInternal, DueUtc: null, Kind: "SignOffPending", MissionId: "MIS-DEMO-01"));
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Contributor("DEPT-A"));
            var task = board.Value!.SingleOrDefault(i => i.SourceId == "SGN-1");
            t.Check("Rôle non-suivi → tâche notification agrégée (file alimentée)", task is not null);
            t.Check("Tâche porte son Kind (routage front)", task?.Kind == "SignOffPending");
            t.Check("Tâche porte sa MissionId (routage SignOffPanel)", task?.MissionId == "MIS-DEMO-01");
        }

        // Scenario US-007: la Source 1 (demandes) reste PORTEUSE de son Kind « InputRequest » (routage front).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Coordinator());
            t.Check("Tâche demande porte Kind=InputRequest",
                board.Value!.Any(i => i.Origin == "InputRequest" && i.Kind == "InputRequest"));
        }
    }
}

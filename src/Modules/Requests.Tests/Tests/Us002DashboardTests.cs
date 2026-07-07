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

        // Scenario: Permission refusée - rôle hors P03/P05.
        {
            var ctx = new TestContext();
            var board = ctx.Module.Dashboard.MyTasks(TestContext.Contributor("DEPT-A"));
            t.Check("Rôle non habilité → refusé", board.Failure == FailureKind.Forbidden);
        }
    }
}

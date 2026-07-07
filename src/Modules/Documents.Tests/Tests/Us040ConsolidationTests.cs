using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>US-040 — Consolider les contributions reçues.</summary>
public static class Us040ConsolidationTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-040 — Consolider les contributions reçues");

        // Scenario: Consolidation nominale - seules les Submitted retenables, filtrées par Document Type.
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "C1", "DEPT-A", submitted: true, selectable: true, deliverableType: DocumentType.BriefingNote);
            ctx.Catalog.Add(TestContext.Mission, "C2", "DEPT-B", submitted: true, selectable: true, deliverableType: DocumentType.BriefingNote);
            ctx.Catalog.Add(TestContext.Mission, "C3", "DEPT-C", submitted: true, selectable: true, deliverableType: DocumentType.BriefingNote);
            ctx.Catalog.Add(TestContext.Mission, "D1", "DEPT-D", submitted: false, selectable: false, deliverableType: DocumentType.BriefingNote); // Draft

            var result = ctx.Module.Consolidation.ListSelectable(TestContext.Advisor(),
                new ConsolidationQuery { MissionId = TestContext.Mission, DocumentType = DocumentType.BriefingNote });

            t.Check("Listage réussi", result.Success);
            t.Check("3 contributions Submitted retenables", result.Value!.Count == 3);
            t.Check("La contribution Draft n'est pas proposée", result.Value!.All(o => o.ContributionId != "D1"));
        }

        // Scenario: filtrage serveur par Department.
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "C1", "DEPT-A");
            ctx.Catalog.Add(TestContext.Mission, "C2", "DEPT-B");
            var result = ctx.Module.Consolidation.ListSelectable(TestContext.Advisor(),
                new ConsolidationQuery { MissionId = TestContext.Mission, DepartmentCode = "DEPT-A" });
            t.Check("Filtre Department → une seule contribution", result.Success && result.Value!.Count == 1);
        }

        // Scenario: Etat Vide - aucune contribution Submitted disponible.
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "D1", "DEPT-A", submitted: false, selectable: false);
            var result = ctx.Module.Consolidation.ListSelectable(TestContext.Advisor(),
                new ConsolidationQuery { MissionId = TestContext.Mission });
            t.Check("Etat Vide → liste vide (message + sortie côté UI)", result.Success && result.Value!.Count == 0);
        }

        // Scenario: Etat Erreur - échec de chargement du catalogue.
        {
            var ctx = new TestContext();
            ctx.Catalog.SimulateUnavailable = true;
            var result = ctx.Module.Consolidation.ListSelectable(TestContext.Advisor(),
                new ConsolidationQuery { MissionId = TestContext.Mission });
            t.Check("Etat Erreur → Unavailable (action Réessayer)", result.Failure == FailureKind.Unavailable);
        }

        // Scenario: Permission refusée - mission hors périmètre (accès direct M9).
        {
            var ctx = new TestContext();
            // M9 n'est pas dans l'allow-list → refusée par défaut (fail-closed, R-G5-06 / DEC-0079).
            var result = ctx.Module.Consolidation.ListSelectable(TestContext.Advisor(),
                new ConsolidationQuery { MissionId = "M9" });
            t.Check("Mission non habilitée → refus neutre (NotFound, non-divulgation)", result.Failure == FailureKind.NotFound);
            t.Check("Refus journalisé", ctx.Audit.HasDenied("ConsolidateContributions"));
        }

        // Scenario: Permission refusée - rôle non pivot (P04).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Consolidation.ListSelectable(TestContext.Contributor(),
                new ConsolidationQuery { MissionId = TestContext.Mission });
            t.Check("Rôle non-P03 → 403", result.Failure == FailureKind.Forbidden);
        }

        // Scenario: Abuse - revalidation d'une sélection contenant une contribution non Submitted (R-CON-03).
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "C1", "DEPT-A", submitted: true, selectable: true);
            ctx.Catalog.Add(TestContext.Mission, "C2", "DEPT-B", submitted: false, selectable: false); // Draft
            var result = ctx.Module.Consolidation.ValidateSelection(
                TestContext.Advisor(), TestContext.Mission, new[] { "C1", "C2" });
            t.Check("Sélection avec Draft → rejetée (R-CON-03)", result.Failure == FailureKind.Conflict);
            t.Check("Tentative journalisée (Blocked)", ctx.Audit.HasBlocked("ContributionSelectionRejected"));
        }

        // Scenario: Abuse - revalidation d'une sélection entièrement conforme → acceptée.
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "C1", "DEPT-A", submitted: true, selectable: true);
            var result = ctx.Module.Consolidation.ValidateSelection(
                TestContext.Advisor(), TestContext.Mission, new[] { "C1" });
            t.Check("Sélection conforme → acceptée", result.Success);
        }
    }
}

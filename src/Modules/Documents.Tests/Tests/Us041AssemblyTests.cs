using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>US-041 — Assembler un Final Document.</summary>
public static class Us041AssemblyTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-041 — Assembler un Final Document");

        // Scenario: Assemblage nominal par Document Type - référence les sources, nouvelle version faisant foi.
        {
            var ctx = new TestContext();
            var ids = ctx.SeedContributions(3, type: DocumentType.BriefingNote);
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                Grouping = Grouping.ByType,
                ContributionIds = ids,
            });

            t.Check("Assemblage réussi", result.Success);
            t.Check("FinalDocument de type BriefingNote", result.Value!.Type == DocumentType.BriefingNote);
            t.Check("Origine = Assembled", result.Value!.Origin == DocumentOrigin.Assembled);
            t.Check("Devient version faisant foi candidate", result.Value!.IsCurrentSourceOfTruth);
            t.Check("Assemblage journalisé", ctx.Audit.Has("DocumentAssembled", "Recorded"));

            ctx.Store.TryGet(FinalDocId.Of(result.Value!.FinalDocId), out var doc);
            t.Check("Référence les 3 contributions sources",
                doc.CurrentSourceOfTruth!.SourceContributions.Count == 3);
        }

        // Scenario: US-041 « Ordre des sections » — l'ordre reçu (ContributionIds) est PRÉSERVÉ dans la
        // version assemblée (le front envoie orderedContributionIds[] ; SourceContributions doit suivre).
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "S-A", "DEPT-A", submitted: true, selectable: true);
            ctx.Catalog.Add(TestContext.Mission, "S-B", "DEPT-B", submitted: true, selectable: true);
            ctx.Catalog.Add(TestContext.Mission, "S-C", "DEPT-C", submitted: true, selectable: true);

            // Ordre volontairement NON trié (C, A, B) : doit être restitué tel quel.
            var ordered = new[] { "S-C", "S-A", "S-B" };
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                ContributionIds = ordered,
            });

            t.Check("Assemblage ordonné réussi", result.Success);
            ctx.Store.TryGet(FinalDocId.Of(result.Value!.FinalDocId), out var doc);
            var got = doc.CurrentSourceOfTruth!.SourceContributions.Select(r => r.Value).ToArray();
            t.Check("Ordre des sections préservé (C, A, B)",
                got.Length == 3 && got[0] == "S-C" && got[1] == "S-A" && got[2] == "S-B");
        }

        // Scenario: volume ~200 contributions (assemblage supporte le volume ; bascule async = infra, hors domaine MVP).
        {
            var ctx = new TestContext();
            var ids = ctx.SeedContributions(200, type: DocumentType.Speech);
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.Speech,
                ContributionIds = ids,
            });
            t.Check("Assemblage de ~200 contributions réussi", result.Success);
        }

        // Scenario: Etat Erreur - échec d'assemblage (persistance indisponible), sélection non perdue.
        {
            var ctx = new TestContext();
            var ids = ctx.SeedContributions(2);
            ctx.Store.SimulateUnavailable = true;
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                ContributionIds = ids,
            });
            t.Check("Echec d'assemblage → Unavailable (Réessayer)", result.Failure == FailureKind.Unavailable);
            t.Check("Aucun document committé", ctx.Store.Count == 0);
        }

        // Scenario: Abuse - assembler à partir d'une contribution non Submitted (R-FIN-02 / R-CON-03).
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "OK1", "DEPT-A", submitted: true, selectable: true);
            ctx.Catalog.Add(TestContext.Mission, "DRAFT1", "DEPT-B", submitted: false, selectable: false);
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                ContributionIds = new[] { "OK1", "DRAFT1" },
            });
            t.Check("Contribution non Submitted → assemblage rejeté", result.Failure == FailureKind.Conflict);
            t.Check("Tentative journalisée (Blocked)", ctx.Audit.HasBlocked("DocumentAssembled"));
            t.Check("Aucun document produit", ctx.Store.Count == 0);
        }

        // Scenario: Abuse - contribution non sélectionnable (reset R-CON-02) refusée.
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "RS1", "DEPT-A", submitted: true, selectable: false); // reset
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                ContributionIds = new[] { "RS1" },
            });
            t.Check("Contribution non sélectionnable → refus (R-CON-02/03)", result.Failure == FailureKind.Conflict);
        }

        // Scenario: Permission refusée - rôle non pivot (P04).
        {
            var ctx = new TestContext();
            var ids = ctx.SeedContributions(1);
            var result = ctx.Module.Assembly.Assemble(TestContext.Contributor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                ContributionIds = ids,
            });
            t.Check("Rôle non-P03 → 403", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé", ctx.Audit.HasDenied("DocumentAssembled"));
        }

        // Scenario: Permission refusée - mission non habilitée.
        {
            var ctx = new TestContext();
            // M9 n'est pas dans l'allow-list → refusée par défaut (fail-closed, R-G5-06 / DEC-0079).
            ctx.Catalog.Add("M9", "C1", "DEPT-A");
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = "M9",
                DocumentType = DocumentType.BriefingNote,
                ContributionIds = new[] { "C1" },
            });
            t.Check("Mission non habilitée → 403", result.Failure == FailureKind.Forbidden);
        }
    }
}

using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>US-043 — Garantir la Source of Truth unique par mission.</summary>
public static class Us043SourceOfTruthTests
{
    private static int CurrentCount(TestContext ctx, string finalDocId)
    {
        ctx.Store.TryGet(FinalDocId.Of(finalDocId), out var doc);
        return doc.Versions.Count(v => v.IsCurrentSourceOfTruth);
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-043 — Source of Truth unique (R-FIN-01 / SEC-REQ-22)");

        // Scenario: Nominal - une nouvelle version supersède l'ancienne (v2 faisant foi, v1 conservée non-courante).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble(); // v1 faisant foi
            var v2 = ctx.Assemble(mission: TestContext.Mission,
                contributionIds: ctx.SeedContributions(2, type: DocumentType.BriefingNote, department: "DEPT-X"));

            t.Check("Même document (même clé mission/type/grouping)", v1.Value!.FinalDocId == v2.Value!.FinalDocId);
            t.Check("Exactement une version faisant foi", CurrentCount(ctx, v1.Value!.FinalDocId) == 1);

            ctx.Store.TryGet(FinalDocId.Of(v1.Value!.FinalDocId), out var doc);
            t.Check("v2 est la version faisant foi", doc.CurrentSourceOfTruth!.Id.Value == v2.Value!.VersionId);
            t.Check("v1 conservée mais non-courante", doc.Versions.Any(x => x.Id.Value == v1.Value!.VersionId && !x.IsCurrentSourceOfTruth));

            // Le badge « faisant foi » pointe sur v2 partout (GetCurrentForKey).
            var current = ctx.Module.Consultation.GetCurrentForKey(
                TestContext.Advisor(), TestContext.Mission, DocumentType.BriefingNote, Grouping.ByType);
            t.Check("Badge « faisant foi » pointe sur v2", current.Success && current.Value!.VersionId == v2.Value!.VersionId);
            t.Check("Bascule journalisée", ctx.Audit.Has("DocumentAssembled", "Recorded"));
        }

        // Scenario: Badge - document non signé → « en attente d'approbation » (jamais couleur seule côté UI).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            var current = ctx.Module.Consultation.GetCurrentForKey(
                TestContext.Advisor(), TestContext.Mission, DocumentType.BriefingNote, Grouping.ByType);
            t.Check("Version faisant foi non signée → badge PendingApproval",
                current.Value!.Badge == SourceOfTruthBadgeState.PendingApproval);
        }

        // Scenario (correctif cohérence) : retour d'approbation BC-05 → BC-04. Une fois la version approuvée,
        // RecordSignOffApproval marque la version signée → le badge bascule PendingApproval → SourceOfTruth. Sans
        // ce chemin, une mission pouvait atteindre Executed alors que current-versions restait PendingApproval.
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            var before = ctx.Module.Consultation.GetCurrentForKey(
                TestContext.Advisor(), TestContext.Mission, DocumentType.BriefingNote, Grouping.ByType);
            t.Check("Avant approbation → PendingApproval",
                before.Value!.Badge == SourceOfTruthBadgeState.PendingApproval);

            var recorded = ctx.Module.SourceOfTruth.RecordSignOffApproval(v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Enregistrement de l'approbation réussi", recorded.Success);

            var after = ctx.Module.Consultation.GetCurrentForKey(
                TestContext.Advisor(), TestContext.Mission, DocumentType.BriefingNote, Grouping.ByType);
            t.Check("Après approbation → badge SourceOfTruth (signée)",
                after.Value!.Badge == SourceOfTruthBadgeState.SourceOfTruth);
            t.Check("Après approbation → IsSigned = true", after.Value!.IsSigned);
            t.Check("Signature journalisée", ctx.Audit.Has("FinalDocumentVersionSigned", "Recorded"));
        }

        // Scenario: Etat Vide - aucune version faisant foi.
        {
            var ctx = new TestContext();
            var current = ctx.Module.Consultation.GetCurrentForKey(
                TestContext.Advisor(), "MIS-EMPTY", DocumentType.Speech, Grouping.ByType);
            t.Check("Aucune version faisant foi → état Vide (NotFound métier)", current.Failure == FailureKind.NotFound);
        }

        // Scenario: Abuse - impossible d'avoir deux versions faisant foi simultanées (bascule atomique).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            var v2 = ctx.Assemble(contributionIds: ctx.SeedContributions(1, department: "DEPT-Y"));
            // Re-marquer explicitement v1 : bascule atomique, v2 repasse non-courante, jamais deux courantes.
            var mark = ctx.Module.SourceOfTruth.MarkAsSourceOfTruth(
                TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Re-marquage v1 réussi", mark.Success);
            t.Check("Toujours exactement une version faisant foi", CurrentCount(ctx, v1.Value!.FinalDocId) == 1);

            ctx.Store.TryGet(FinalDocId.Of(v1.Value!.FinalDocId), out var doc);
            t.Check("v1 redevient faisant foi, v2 non-courante",
                doc.CurrentSourceOfTruth!.Id.Value == v1.Value!.VersionId);
            t.Check("Supersession journalisée", ctx.Audit.Has("FinalDocumentVersionSuperseded", "Recorded"));
        }

        // Scenario: Permission refusée - marquage par un rôle non pivot.
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            var mark = ctx.Module.SourceOfTruth.MarkAsSourceOfTruth(
                TestContext.Contributor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Rôle non-P03 → 403", mark.Failure == FailureKind.Forbidden);
        }
    }
}

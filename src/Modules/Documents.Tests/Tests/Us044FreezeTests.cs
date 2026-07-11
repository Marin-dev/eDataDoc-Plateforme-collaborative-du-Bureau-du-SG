using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>US-044 — Figer la version soumise au Sign-off [INTÉGRATION inter-BC : BC-05].</summary>
public static class Us044FreezeTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-044 — Figer la version soumise au sign-off (R-FIN-04 / R-SGN-03)");

        // Scenario: Nominal - figement à la soumission ; édition de la version figée refusée par le domaine.
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            var submit = ctx.Module.SignOff.SubmitForSignOff(TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);

            t.Check("Soumission réussie", submit.Success);
            t.Check("Version figée (immuable)", submit.Value!.IsFrozen);
            t.Check("BC-05 notifié via le port (SignOffSubmission)", ctx.SignOffGateway.Submissions.Count == 1);
            t.Check("Figement journalisé", ctx.Audit.Has("VersionFrozen", "Recorded"));

            var edit = ctx.Module.Assembly.EditVersion(
                TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId, "content://retouche");
            t.Check("Edition d'une version figée → refusée par le domaine (Conflict)", edit.Failure == FailureKind.Conflict);
        }

        // Scenario: Nouvelle version après modification - le sign-off en cours sur v1 est invalidé (R-SGN-03).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            ctx.Module.SignOff.SubmitForSignOff(TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);

            // Une modification passe par une NOUVELLE version (assemblage v2).
            var v2 = ctx.Assemble(contributionIds: ctx.SeedContributions(1, department: "DEPT-Z"));

            ctx.Store.TryGet(FinalDocId.Of(v1.Value!.FinalDocId), out var doc);
            var v1State = doc.Versions.Single(x => x.Id.Value == v1.Value!.VersionId);
            t.Check("Sign-off de v1 invalidé (R-SGN-03)", v1State.SignOffInvalidated);
            t.Check("BC-05 notifié de l'invalidation via le port", ctx.SignOffGateway.Invalidations.Any(i => i.Version.Value == v1.Value!.VersionId));
            t.Check("v2 est la nouvelle version faisant foi (nouveau sign-off requis)",
                doc.CurrentSourceOfTruth!.Id.Value == v2.Value!.VersionId && !doc.CurrentSourceOfTruth!.SubmittedForSignOff);
        }

        // Scenario: Abuse AB-04 - réutiliser un sign-off sur un contenu modifié → domaine refuse l'édition.
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            ctx.Module.SignOff.SubmitForSignOff(TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            var edit = ctx.Module.Assembly.EditVersion(
                TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId, "content://falsifie");
            t.Check("AB-04 : mutation d'une version figée refusée (R-FIN-04 / SEC-REQ-21)", edit.Failure == FailureKind.Conflict);
        }

        // Scenario: Garde - soumettre une version déjà soumise → conflit (pas de double soumission).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            ctx.Module.SignOff.SubmitForSignOff(TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            var again = ctx.Module.SignOff.SubmitForSignOff(TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Seconde soumission de la même version → conflit", again.Failure == FailureKind.Conflict);
        }

        // Scenario: Permission refusée - soumission par un rôle non pivot.
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            var submit = ctx.Module.SignOff.SubmitForSignOff(TestContext.Contributor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("Rôle non-P03 → 403", submit.Failure == FailureKind.Forbidden);
        }

        // Scenario: Aucun acteur ne peut « défiger » (pas d'API de défigement exposée).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            ctx.Module.SignOff.SubmitForSignOff(TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            ctx.Store.TryGet(FinalDocId.Of(v1.Value!.FinalDocId), out var doc);
            t.Check("La version reste figée (aucun défigement possible)",
                doc.Versions.Single(x => x.Id.Value == v1.Value!.VersionId).IsFrozen);
        }
    }
}

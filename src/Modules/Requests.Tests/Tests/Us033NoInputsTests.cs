using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-033 — Déclarer « No Inputs Intended » pour clore proprement ma ligne.</summary>
public static class Us033NoInputsTests
{
    private static string SeedDraft(TestContext ctx, string dept = "DEPT-A")
    {
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        return created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-033 — Déclarer « No Inputs Intended »");

        // Scenario: Déclaration nominale (Pending → NoInputsIntended, R-INP-04, aucune Contribution).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Lifecycle.DeclareNoInputs(TestContext.Contributor("DEPT-A"), draftId, "Rien à fournir");

            t.Check("Déclaration réussie", result.Success);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft passé en NoInputsIntended", draft.Status == DraftStatus.NoInputsIntended);
            t.Check("Aucune Contribution créée", ctx.ContributionStore.All().Count == 0);
            t.Check("Action journalisée", ctx.Audit.Has("NoInputsDeclared", "Recorded"));
        }

        // Scenario: Erreur - transition depuis un statut non Pending (Submitted).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "x" });
            var result = ctx.Module.Lifecycle.DeclareNoInputs(TestContext.Contributor("DEPT-A"), draftId);
            t.Check("Déclaration depuis Submitted → refusée (conflit)", result.Failure == FailureKind.Conflict);
        }

        // Scenario: Abuse - déclaration sur un Draft d'une autre Department → 404 NEUTRE + journalisé.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx, "DEPT-A");
            var foreign = ctx.Module.Lifecycle.DeclareNoInputs(TestContext.Contributor("DEPT-B"), draftId);
            var absent = ctx.Module.Lifecycle.DeclareNoInputs(TestContext.Contributor("DEPT-B"), "DRF-INEXISTANT");
            // R-AUDIT-02 : hors périmètre en écriture = 404 NEUTRE (et non 403) — indistinguable d'un draft
            // absent (plus d'oracle d'existence) ; la tentative reste journalisée côté serveur.
            t.Check("Autre Department → 404 NEUTRE (pas d'oracle 403 vs 404)", foreign.Failure == FailureKind.NotFound);
            t.Check("Hors périmètre indistinguable d'un draft absent (même 404)", foreign.Failure == absent.Failure);
            t.Check("Événement journalisé (Denied)", ctx.Audit.HasDenied("DeclareNoInputs"));
        }

        // Scenario: Permission refusée - rôle non contributeur (DataDoc).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Lifecycle.DeclareNoInputs(TestContext.DataDoc(), draftId);
            t.Check("Rôle non-P04 → refusé, rien modifié", result.Failure == FailureKind.Forbidden);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft inchangé (Pending)", draft.Status == DraftStatus.Pending);
        }
    }
}

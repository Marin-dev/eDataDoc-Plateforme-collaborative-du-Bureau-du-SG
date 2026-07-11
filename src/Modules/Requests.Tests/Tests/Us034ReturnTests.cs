using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-034 — Renvoyer une contribution pour révision.</summary>
public static class Us034ReturnTests
{
    private static (TestContext ctx, string draftId) SeedSubmitted(string dept = "DEPT-A")
    {
        var ctx = new TestContext();
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        var draftId = created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
        ctx.Module.Contribution.Submit(TestContext.Contributor(dept),
            new SubmitContributionCommand { DraftId = draftId, InlineContent = "Première version" });
        return (ctx, draftId);
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-034 — Renvoyer pour révision");

        // Scenario: Renvoi nominal (Submitted → Pending, R-INP-05, historique conservé, R-CON-02).
        {
            var (ctx, draftId) = SeedSubmitted();
            var result = ctx.Module.Lifecycle.ReturnForRevision(TestContext.DataDoc(), draftId, "Merci de préciser la section 2.");

            t.Check("Renvoi réussi", result.Success);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft repassé en Pending", draft.Status == DraftStatus.Pending);
            t.Check("Feedback conservé dans l'historique de révision", draft.RevisionHistory.Count == 1);
            t.Check("Contribution précédente conservée mais non sélectionnable",
                ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).All(c => !c.SelectableForAssembly));
            t.Check("Action journalisée", ctx.Audit.Has("ContributionResetToPending", "Recorded"));
        }

        // Scenario: Erreur - reset depuis un statut non Submitted (Pending).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            var result = ctx.Module.Lifecycle.ReturnForRevision(TestContext.DataDoc(), draftId, "feedback");
            t.Check("Reset depuis Pending → refusé (conflit)", result.Failure == FailureKind.Conflict);
        }

        // Scenario: Abuse - un contributeur tente de renvoyer (privilège DataDoc) → 403 + journalisé.
        {
            var (ctx, draftId) = SeedSubmitted();
            var result = ctx.Module.Lifecycle.ReturnForRevision(TestContext.Contributor("DEPT-A"), draftId, "x");
            t.Check("Contributeur → 403", result.Failure == FailureKind.Forbidden);
            t.Check("Événement journalisé", ctx.Audit.HasDenied("ReturnForRevision"));
        }

        // Scenario: Historique préservé après resoumission (nouvelle Contribution + ancienne consultable).
        {
            var (ctx, draftId) = SeedSubmitted();
            ctx.Module.Lifecycle.ReturnForRevision(TestContext.DataDoc(), draftId, "à corriger");
            var resubmit = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "Version corrigée" });

            t.Check("Resoumission réussie", resubmit.Success);
            var history = ctx.ContributionStore.ForDraft(DraftId.Of(draftId));
            t.Check("Deux Contributions (historique préservé)", history.Count == 2);
            // US-039 (porte de révision #1) : la contribution resoumise repart EN ATTENTE DE RÉVISION — elle
            // n'est PAS sélectionnable tant que le DataDoc ne l'a pas re-validée (R-CON-03). Aucune des deux
            // (ni l'ancienne invalidée, ni la nouvelle en attente) n'est donc sélectionnable avant validation.
            t.Check("Aucune Contribution sélectionnable avant nouvelle validation",
                history.Count(c => c.SelectableForAssembly) == 0);
            t.Check("La resoumise est en attente de révision",
                history.OrderBy(c => c.SubmittedAtUtc).Last().ReviewStatus == ContributionReviewStatus.PendingReview);
        }

        // Scenario (R-AUDIT-04) : le read model CONTRIBUTEUR expose le dernier motif de renvoi. Un Pending
        // POST-renvoi est ainsi distinguable d'un Pending initial (bannière + motif côté Draft Zone).
        {
            var (ctx, draftId) = SeedSubmitted();

            // Avant renvoi : aucun renvoi projeté.
            var before = ctx.Module.RequestCentre.GetMyDraft(TestContext.Contributor("DEPT-A"), draftId);
            t.Check("Avant renvoi : LastRevision null", before.Success && before.Value!.LastRevision is null);

            ctx.Module.Lifecycle.ReturnForRevision(TestContext.DataDoc(), draftId, "Préciser la section budget.");

            var after = ctx.Module.RequestCentre.GetMyDraft(TestContext.Contributor("DEPT-A"), draftId);
            t.Check("Après renvoi : Draft repassé Pending", after.Success && after.Value!.Status == DerivedDraftStatus.Pending);
            t.Check("Après renvoi : motif projeté au contributeur",
                after.Value!.LastRevision is { Feedback: "Préciser la section budget." });
        }
    }
}

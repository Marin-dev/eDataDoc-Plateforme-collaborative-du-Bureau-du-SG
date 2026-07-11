using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>
/// US-032 (R-AUDIT-05) — Enregistrer le BROUILLON serveur d'une contribution SANS la soumettre. Le Draft
/// reste Pending, aucune Contribution n'est créée, aucun événement de soumission n'est émis ; le contenu
/// et les sujets sont restitués au contributeur par le read model à la réouverture.
/// </summary>
public static class Us032SaveDraftTests
{
    private static (TestContext ctx, string draftId) SeedPending(string dept = "DEPT-A")
    {
        var ctx = new TestContext();
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        var draftId = created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
        return (ctx, draftId);
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-032 — Enregistrer le brouillon (persistance serveur)");

        // Scenario: Nominal - sauvegarde du brouillon, Draft reste Pending, aucune Contribution.
        {
            var (ctx, draftId) = SeedPending();
            var result = ctx.Module.Lifecycle.SaveDraft(
                TestContext.Contributor("DEPT-A"), draftId, "Travail en cours…", new[] { "Budget", "Sécurité" });

            t.Check("Sauvegarde réussie", result.Success);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft reste Pending (pas de soumission)", draft.Status == DraftStatus.Pending);
            t.Check("Aucune Contribution créée", ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Count == 0);
            t.Check("Contenu de travail persisté", draft.WorkingContent == "Travail en cours…");
            t.Check("Sujets persistés", draft.ProposedTopics.Count == 2);
            t.Check("Sauvegarde journalisée", ctx.Audit.Has("ContributionDraftSaved", "Recorded"));

            // Restitution par le read model contributeur (réouverture).
            var reopened = ctx.Module.RequestCentre.GetMyDraft(TestContext.Contributor("DEPT-A"), draftId);
            t.Check("Read model restitue le contenu de travail", reopened.Value!.WorkingContent == "Travail en cours…");
            t.Check("Read model restitue les sujets", reopened.Value!.ProposedTopics is { Count: 2 });
        }

        // Scenario: Abuse - rôle non contributeur → 403 neutre + journalisé.
        {
            var (ctx, draftId) = SeedPending();
            var result = ctx.Module.Lifecycle.SaveDraft(TestContext.DataDoc(), draftId, "x", System.Array.Empty<string>());
            t.Check("Non-contributeur → 403", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé", ctx.Audit.HasDenied("SaveDraft"));
        }

        // Scenario: Cloisonnement - contributeur d'une AUTRE Department → 404 NEUTRE (non-divulgation).
        {
            var (ctx, draftId) = SeedPending();
            var result = ctx.Module.Lifecycle.SaveDraft(TestContext.Contributor("DEPT-B"), draftId, "x", System.Array.Empty<string>());
            t.Check("Hors périmètre → 404 neutre", result.Failure == FailureKind.NotFound);
        }

        // Scenario: État - un Draft déjà soumis ne peut plus être enregistré comme brouillon (409).
        {
            var (ctx, draftId) = SeedPending();
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "Soumis" });
            var result = ctx.Module.Lifecycle.SaveDraft(TestContext.Contributor("DEPT-A"), draftId, "x", System.Array.Empty<string>());
            t.Check("Brouillon sur Draft soumis → conflit", result.Failure == FailureKind.Conflict);
        }
    }
}

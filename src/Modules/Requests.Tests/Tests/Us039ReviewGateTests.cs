using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>
/// US-039 — Porte de révision #1 : valider une contribution reçue avant assemblage. Couvre la branche
/// VALIDER (nouvelle) et son articulation avec la branche RENVOYER (US-034). Invariants prouvés : une
/// contribution non validée n'est PAS sélectionnable (R-CON-03) ; seul P03 valide/renvoie (P04/P05 refusés,
/// journalisés) ; validation possible seulement depuis Submitted ; décision tracée ; le renvoi exige un motif.
/// </summary>
public static class Us039ReviewGateTests
{
    private static (TestContext ctx, string draftId) SeedSubmitted(string dept = "DEPT-A")
    {
        var ctx = new TestContext();
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        var draftId = created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
        ctx.Module.Contribution.Submit(TestContext.Contributor(dept),
            new SubmitContributionCommand { DraftId = draftId, InlineContent = "Première version de la contribution." });
        return (ctx, draftId);
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-039 — Porte de révision #1 (valider avant assemblage)");

        // Scenario [serveur] : Validation nominale d'une contribution soumise → sélectionnable + tracée.
        {
            var (ctx, draftId) = SeedSubmitted();

            // Avant validation : la contribution est en attente de révision, NON sélectionnable (R-CON-03).
            var before = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Avant validation : PendingReview + non sélectionnable",
                before.ReviewStatus == ContributionReviewStatus.PendingReview && !before.SelectableForAssembly);

            var result = ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftId);
            t.Check("Validation réussie (P03)", result.Success);

            var after = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Après validation : Validated + sélectionnable (R-CON-03)",
                after.ReviewStatus == ContributionReviewStatus.Validated && after.SelectableForAssembly);
            t.Check("Traçabilité : validée par le P03 / horodatage serveur",
                after.ValidatedByProfileId == "P03-DSG" && after.ValidatedAtUtc == ctx.Clock.UtcNow);
            t.Check("Décision journalisée (append-only)", ctx.Audit.Has("ContributionValidated", "Recorded"));
            t.Check("Classification INCHANGÉE par la validation",
                after.Classification == before.Classification);
        }

        // Scenario [serveur] : Une contribution non validée n'est PAS listée comme sélectionnable, mais figure
        // dans la file de révision comme « à décider ».
        {
            var (ctx, draftId) = SeedSubmitted();
            var review = ctx.Module.Review.ListForReview(TestContext.DataDoc(), "MIS-001");
            t.Check("File de révision peuplée (1 contribution à réviser)",
                review.Success && review.Value!.Count == 1);
            t.Check("Item en attente de révision (non validé)",
                review.Value!.Single().ReviewStatus == ContributionReviewStatus.PendingReview);
            t.Check("Aperçu texte projeté (inerte)",
                review.Value!.Single().ContentPreview.Contains("Première version"));

            ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftId);
            var afterReview = ctx.Module.Review.ListForReview(TestContext.DataDoc(), "MIS-001");
            t.Check("Après validation : l'item passe Validated dans la file",
                afterReview.Value!.Single().ReviewStatus == ContributionReviewStatus.Validated);
        }

        // Scenario [serveur] : la validation n'est possible que depuis Submitted (Pending → refus 409).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value; // Pending, jamais soumis
            var result = ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftId);
            t.Check("Validation depuis Pending → conflit (409)", result.Failure == FailureKind.Conflict);
        }

        // Scenario [serveur] : re-valider une contribution déjà validée → conflit (idempotence défensive).
        {
            var (ctx, draftId) = SeedSubmitted();
            ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftId);
            var again = ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftId);
            t.Check("Re-validation → conflit (déjà validée)", again.Failure == FailureKind.Conflict);
        }

        // Scenario [abuse] : un contributeur (P04) tente de valider → 403 serveur + journalisé.
        {
            var (ctx, draftId) = SeedSubmitted();
            var result = ctx.Module.Review.ValidateContribution(TestContext.Contributor("DEPT-A"), draftId);
            t.Check("Contributeur (P04) → 403", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative P04 journalisée", ctx.Audit.HasDenied("ValidateContribution"));
            var still = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Contribution reste non sélectionnable après tentative P04", !still.SelectableForAssembly);
        }

        // Scenario [abuse] : un Support/Coordinator (P05) tente de valider → 403 serveur + journalisé (ownership humain).
        {
            var (ctx, draftId) = SeedSubmitted();
            var result = ctx.Module.Review.ValidateContribution(TestContext.Coordinator(), draftId);
            t.Check("Support (P05) → 403 (ne décide pas)", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative P05 journalisée", ctx.Audit.HasDenied("ValidateContribution"));
        }

        // Scenario [abuse] : P05 tente de RENVOYER pour révision → 403 (US-039 : P05 ne décide pas — matrice BC-08).
        {
            var (ctx, draftId) = SeedSubmitted();
            var result = ctx.Module.Lifecycle.ReturnForRevision(TestContext.Coordinator(), draftId, "à corriger");
            t.Check("Renvoi par P05 → 403", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative de renvoi P05 journalisée", ctx.Audit.HasDenied("ReturnForRevision"));
        }

        // Scenario [serveur] : renvoi SANS motif → refusé (motif obligatoire, US-034/US-039).
        {
            var (ctx, draftId) = SeedSubmitted();
            var result = ctx.Module.Lifecycle.ReturnForRevision(TestContext.DataDoc(), draftId, "   ");
            t.Check("Renvoi sans motif → validation refusée (422)", result.Failure == FailureKind.Validation);
            var still = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft reste Submitted (renvoi non appliqué faute de motif)", still.Status == DraftStatus.Submitted);
        }

        // Scenario [front-back] : renvoi depuis la porte #1 (branche US-034) → non sélectionnable + Draft Pending.
        {
            var (ctx, draftId) = SeedSubmitted();
            ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftId); // d'abord validée…
            var validated = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Validée puis…", validated.SelectableForAssembly);

            // …le DataDoc change d'avis et renvoie : la validation est annulée, la contribution non sélectionnable.
            var ret = ctx.Module.Lifecycle.ReturnForRevision(TestContext.DataDoc(), draftId, "Merci de préciser la section budget.");
            t.Check("Renvoi réussi (P03)", ret.Success);
            var afterReturn = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Après renvoi : non sélectionnable (R-CON-02) + retombe PendingReview",
                !afterReturn.SelectableForAssembly && afterReturn.ReviewStatus == ContributionReviewStatus.PendingReview);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft repassé en Pending (branche US-034)", draft.Status == DraftStatus.Pending);
            t.Check("Renvoyée → n'apparaît plus dans la file de révision (Draft non Submitted)",
                ctx.Module.Review.ListForReview(TestContext.DataDoc(), "MIS-001").Value!.Count == 0);
        }

        // Scenario [front] : P04/P05 ne peuvent pas consulter la file de révision (403 neutre) ; P03 oui (vide si rien).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A"); // aucune contribution soumise
            t.Check("File de révision P03 vide (aucune contribution reçue)",
                ctx.Module.Review.ListForReview(TestContext.DataDoc(), "MIS-001") is { Success: true, Value.Count: 0 });
            t.Check("Contributeur P04 → file de révision refusée (403)",
                ctx.Module.Review.ListForReview(TestContext.Contributor("DEPT-A"), "MIS-001").Failure == FailureKind.Forbidden);
            t.Check("Support P05 → file de révision refusée (403)",
                ctx.Module.Review.ListForReview(TestContext.Coordinator(), "MIS-001").Failure == FailureKind.Forbidden);
        }
    }
}

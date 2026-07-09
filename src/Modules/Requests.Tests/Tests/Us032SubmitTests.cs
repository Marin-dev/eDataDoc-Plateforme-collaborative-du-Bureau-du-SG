using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-032 — Compléter et soumettre ma contribution.</summary>
public static class Us032SubmitTests
{
    private static string SeedDraft(TestContext ctx, string dept = "DEPT-A")
    {
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        return created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-032 — Soumettre ma contribution");

        // Scenario: Soumission nominale (Pending → Submitted, R-CON-01).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "Voici ma contribution." });

            t.Check("Soumission réussie", result.Success);
            t.Check("Accusé de réception (référence Contribution)", !string.IsNullOrEmpty(result.Value!.ContributionId));
            // US-039 (porte de révision #1) : une contribution reçue est EN ATTENTE DE RÉVISION et N'EST PAS
            // sélectionnable pour l'assemblage tant qu'un DataDoc ne l'a pas validée (R-CON-03).
            var submitted = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Une Contribution créée en attente de révision (non sélectionnable avant validation)",
                !submitted.SelectableForAssembly && submitted.ReviewStatus == ContributionReviewStatus.PendingReview);
            t.Check("Soumission journalisée", ctx.Audit.Has("ContributionSubmitted", "Recorded"));

            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft passé en Submitted", draft.Status == DraftStatus.Submitted);
        }

        // Scenario: Proposition de sujets bornée à 5 (US-032).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    InlineContent = "Contribution",
                    ProposedTopics = new[] { "s1", "s2", "s3", "s4", "s5", "s6" },
                });
            t.Check("6e sujet refusé (limite de 5)", !result.Success && result.Field == "proposedTopics");
        }

        // Scenario: Abuse AB-07 - fichier Office malveillant rejeté avant stockage.
        {
            var ctx = new TestContext(StubAttachmentScanner.AlwaysMalicious());
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    Attachments = new[] { new IncomingAttachment("brief.docx", "application/vnd.openxmlformats", 1024, "ref-1") },
                });
            t.Check("Fichier malveillant → soumission refusée", !result.Success);
            t.Check("Aucune Contribution créée à partir du fichier", ctx.ContributionStore.All().Count == 0);
            t.Check("Événement journalisé (Blocked)", ctx.Audit.HasBlocked("ContributionAttachmentBlocked"));

            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft reste Pending après rejet", draft.Status == DraftStatus.Pending);
        }

        // Scenario: Erreur - upload non conforme (extension non autorisée) via le scanner de conformité.
        {
            var ctx = new TestContext(new ConformanceAttachmentScanner());
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    Attachments = new[] { new IncomingAttachment("macro.exe", "application/octet-stream", 1024, "ref-x") },
                });
            t.Check("Upload non conforme → refusé (message actionnable)", result.Failure == FailureKind.Validation);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft reste Pending", draft.Status == DraftStatus.Pending);
        }

        // Scenario: Contenu vide (ni inline ni fichier) → refusé.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId });
            t.Check("Aucun contenu → refusé", result.Failure == FailureKind.Validation);
        }

        // Scenario: Abuse cloisonnement - contributeur B soumet sur un Draft de A → 404 NEUTRE (pas d'oracle).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx, "DEPT-A");
            var existingButForeign = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-B"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "x" });
            var trulyAbsent = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-B"),
                new SubmitContributionCommand { DraftId = "DRF-INEXISTANT", InlineContent = "x" });
            // R-AUDIT-02 : hors périmètre en ÉCRITURE = 404 NEUTRE (et non 403) — indistinguable d'un draft
            // absent : plus d'oracle d'existence. La tentative reste journalisée côté serveur.
            t.Check("Contributeur d'une autre Department → 404 NEUTRE (pas d'oracle 403 vs 404)",
                existingButForeign.Failure == FailureKind.NotFound);
            t.Check("Draft existant-hors-périmètre indistinguable d'un draft absent (même 404)",
                existingButForeign.Failure == trulyAbsent.Failure);
            t.Check("Tentative journalisée côté serveur (Denied)", ctx.Audit.HasDenied("SubmitContribution"));
        }

        // Scenario: Permission refusée - rôle non contributeur (DataDoc) → 403.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.DataDoc(),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "x" });
            t.Check("Rôle non-P04 → 403", result.Failure == FailureKind.Forbidden);
        }

        // Scenario: Un Draft déjà Submitted ne recrée pas de Contribution (invariant US-032).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var p04 = TestContext.Contributor("DEPT-A");
            ctx.Module.Contribution.Submit(p04, new SubmitContributionCommand { DraftId = draftId, InlineContent = "1" });
            var second = ctx.Module.Contribution.Submit(p04, new SubmitContributionCommand { DraftId = draftId, InlineContent = "2" });
            t.Check("Seconde soumission sur un Draft déjà Submitted → conflit", second.Failure == FailureKind.Conflict);
            t.Check("Une seule Contribution existe", ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Count == 1);
        }
    }
}

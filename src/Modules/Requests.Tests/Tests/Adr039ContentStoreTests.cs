using System.Text;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>
/// ADR-039 (POC content store) — persister le CONTENU RÉEL d'une pièce jointe à la soumission puis le
/// RELIRE derrière une garde d'accès serveur (aperçu in-app). Prouve : l'aller-retour stockage→lecture, la
/// garde (403 hors rôle, 404 neutre hors périmètre), le scan AVANT stockage (aucun octet si rejet), la
/// posture Production fail-closed (aucun octet stocké ni servi), et la non-exposition du ContentRef.
/// </summary>
public static class Adr039ContentStoreTests
{
    private const string DeptA = "DEPT-A";
    private const string DeptB = "DEPT-B";

    private static string SeedDraft(TestContext ctx, string dept = DeptA)
    {
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        return created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
    }

    private static string B64(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    public static void Run(TestRunner t)
    {
        t.Section("ADR-039 — Content store des pièces jointes : aller-retour + garde");

        // Scenario: Aller-retour stockage→lecture (NonProduction). Le contributeur soumet un fichier AVEC ses
        // octets ; le DataDoc relit l'aperçu (pièce jointe marquée prévisualisable + URI) et récupère les octets.
        {
            var ctx = new TestContext(); // content store en mémoire par défaut
            var draftId = SeedDraft(ctx);
            const string body = "Contenu binaire fictif de la pièce jointe.";
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor(DeptA),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    InlineContent = "Ma contribution.",
                    Attachments = new[] { new IncomingAttachment("brief.docx",
                        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                        body.Length, "upload://brief.docx", ContentBase64: B64(body)) },
                });
            t.Check("Soumission réussie", result.Success);
            var contributionId = result.Value!.ContributionId;

            t.Check("Octets réellement persistés dans le content store", ctx.ContentStore!.Count == 1);

            // Aperçu (P03) : la pièce jointe est prévisualisable et porte une URI gardée (jamais le ContentRef).
            var preview = ctx.Module.Content.GetPreview(TestContext.DataDoc(), contributionId);
            t.Check("Aperçu autorisé (P03)", preview.Success);
            var attachment = preview.Value!.Attachments.Single();
            t.Check("Pièce jointe marquée prévisualisable", attachment.IsPreviewable);
            t.Check("URI de contenu gardée présente (par index, jamais le ContentRef)",
                attachment.PreviewContentUri == $"/api/v1/contributions/{contributionId}/attachments/0/content"
                && !attachment.PreviewContentUri.Contains("upload://"));
            t.Check("Texte intégral exposé dans l'aperçu", preview.Value!.FullContent == "Ma contribution.");

            // Lecture des octets (P03) : les mêmes octets reviennent, avec le vrai nom de fichier et type.
            var content = ctx.Module.Content.GetAttachmentContent(TestContext.DataDoc(), contributionId, 0);
            t.Check("Récupération des octets autorisée (P03)", content.Success);
            t.Check("Octets relus == octets soumis (aller-retour)",
                Encoding.UTF8.GetString(content.Value!.Bytes) == body);
            t.Check("Nom de fichier réel préservé", content.Value!.Filename == "brief.docx");
            t.Check("Consultation journalisée (contenu)", ctx.Audit.Has("AttachmentContentDownloaded", "Recorded"));
        }

        // Scenario: Le contributeur (P04) rattaché à la Direction relit AUSSI son propre contenu.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor(DeptA),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    Attachments = new[] { new IncomingAttachment("note.docx", "application/octet-stream", 3,
                        "upload://note.docx", ContentBase64: B64("abc")) },
                });
            var content = ctx.Module.Content.GetAttachmentContent(TestContext.Contributor(DeptA), result.Value!.ContributionId, 0);
            t.Check("Contributeur de la Direction relit son contenu (P04 rattaché)", content.Success);
        }

        // Scenario: GARDE — rôle non habilité (P05 support) → 403 neutre + journalisé.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor(DeptA),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    Attachments = new[] { new IncomingAttachment("x.docx", "application/octet-stream", 1,
                        "upload://x.docx", ContentBase64: B64("x")) },
                });
            var preview = ctx.Module.Content.GetPreview(TestContext.Coordinator(), result.Value!.ContributionId);
            var content = ctx.Module.Content.GetAttachmentContent(TestContext.Coordinator(), result.Value!.ContributionId, 0);
            t.Check("Aperçu refusé au rôle non habilité (P05) → 403", preview.Failure == FailureKind.Forbidden);
            t.Check("Contenu refusé au rôle non habilité (P05) → 403", content.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé", ctx.Audit.HasDenied("PreviewContribution") || ctx.Audit.HasDenied("DownloadAttachment"));
        }

        // Scenario: GARDE — cloisonnement Department. Un contributeur d'une AUTRE Direction (P04 DEPT-B) →
        // 404 NEUTRE (indistinct d'un introuvable — aucun oracle).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx, DeptA);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor(DeptA),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    Attachments = new[] { new IncomingAttachment("y.docx", "application/octet-stream", 1,
                        "upload://y.docx", ContentBase64: B64("y")) },
                });
            var foreignPreview = ctx.Module.Content.GetPreview(TestContext.Contributor(DeptB), result.Value!.ContributionId);
            var foreignContent = ctx.Module.Content.GetAttachmentContent(TestContext.Contributor(DeptB), result.Value!.ContributionId, 0);
            var trulyAbsent = ctx.Module.Content.GetPreview(TestContext.Contributor(DeptB), "CON-INEXISTANT");
            t.Check("Aperçu hors périmètre → 404 NEUTRE", foreignPreview.Failure == FailureKind.NotFound);
            t.Check("Contenu hors périmètre → 404 NEUTRE", foreignContent.Failure == FailureKind.NotFound);
            t.Check("Hors périmètre indistinct d'un introuvable (même 404 — aucun oracle)",
                foreignPreview.Failure == trulyAbsent.Failure);
            t.Check("Tentative hors périmètre journalisée (Denied)",
                ctx.Audit.HasDenied("PreviewContribution") || ctx.Audit.HasDenied("DownloadAttachment"));
        }

        // Scenario: SCAN AVANT STOCKAGE — un fichier malveillant est rejeté, AUCUN octet n'est stocké.
        {
            var ctx = new TestContext(StubAttachmentScanner.AlwaysMalicious());
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor(DeptA),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    Attachments = new[] { new IncomingAttachment("evil.docx", "application/octet-stream", 4,
                        "upload://evil.docx", ContentBase64: B64("evil")) },
                });
            t.Check("Fichier malveillant → soumission refusée", !result.Success);
            t.Check("Aucun octet stocké après rejet du scan (scan AVANT stockage)", ctx.ContentStore!.Count == 0);
        }

        // Scenario: PRODUCTION FAIL-CLOSED — content store désactivé : aucun octet stocké ni servi.
        {
            var ctx = new TestContext(enableContentStore: false); // NullAttachmentContentStore (posture Production)
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor(DeptA),
                new SubmitContributionCommand
                {
                    DraftId = draftId,
                    Attachments = new[] { new IncomingAttachment("p.docx", "application/octet-stream", 1,
                        "upload://p.docx", ContentBase64: B64("prod")) },
                });
            t.Check("Soumission réussie (métadonnées seules)", result.Success);
            var preview = ctx.Module.Content.GetPreview(TestContext.DataDoc(), result.Value!.ContributionId);
            t.Check("Aperçu OK mais pièce NON prévisualisable (fail-closed)",
                preview.Success && !preview.Value!.Attachments.Single().IsPreviewable
                && preview.Value!.Attachments.Single().PreviewContentUri is null);
            var content = ctx.Module.Content.GetAttachmentContent(TestContext.DataDoc(), result.Value!.ContributionId, 0);
            t.Check("Aucun octet servi en Production → 404 neutre", content.Failure == FailureKind.NotFound);
        }

        // Scenario: index de pièce jointe hors bornes → 404 neutre (aucun oracle).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor(DeptA),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "texte sans pièce jointe" });
            var content = ctx.Module.Content.GetAttachmentContent(TestContext.DataDoc(), result.Value!.ContributionId, 5);
            t.Check("Index hors bornes → 404 neutre", content.Failure == FailureKind.NotFound);
        }
    }
}

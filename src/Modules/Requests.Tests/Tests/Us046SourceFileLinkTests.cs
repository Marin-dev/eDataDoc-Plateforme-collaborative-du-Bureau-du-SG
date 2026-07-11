using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>
/// US-046 — Lien / chemin de fichier sur la Contribution (BC-03, DEC-0109). Validation de schéma
/// (liste blanche), stockage tel quel, journalisation, abuse cases (schéma dangereux), bornage de
/// longueur, et relâche file:/UNC en NonProduction uniquement (via le composition root).
/// </summary>
public static class Us046SourceFileLinkTests
{
    private static string SeedDraft(TestContext ctx, string dept = "DEPT-A")
    {
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        return created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-046 — Lien fichier sur contribution");

        // Scenario [serveur] : URL https (SharePoint) stockée TELLE QUELLE + journalisée.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            const string link = "https://contoso.sharepoint.com/sites/SG/Documents/brief.docx?web=1";
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "Ma contribution.", SourceFileLink = link });

            t.Check("Soumission avec lien https → succès", result.Success);
            t.Check("Lien renvoyé dans l'accusé (affichage immédiat)", result.Value!.SourceFileLink == link);
            var contribution = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Lien STOCKÉ TEL QUEL (aucune réécriture serveur)", contribution.SourceFileLink == link);
            t.Check("Saisie du lien journalisée (ContributionLinkSet)", ctx.Audit.Has("ContributionLinkSet", "Recorded"));
        }

        // Scenario [serveur] ABUSE : schéma javascript: REJETÉ (422), jamais stocké, pas de contribution.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "x", SourceFileLink = "javascript:alert(document.cookie)" });

            t.Check("javascript: → rejeté (Validation 422)", result.Failure == FailureKind.Validation);
            t.Check("Champ d'erreur = sourceFileLink", result.Field == "sourceFileLink");
            t.Check("Aucune Contribution créée (lien dangereux non stocké)", ctx.ContributionStore.All().Count == 0);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft reste Pending après rejet du lien", draft.Status == DraftStatus.Pending);
        }

        // Scenario [serveur] ABUSE : autres schémas dangereux/hors liste rejetés (data:, vbscript:, http en clair).
        {
            var ctx = new TestContext();
            foreach (var bad in new[] { "data:text/html;base64,PHNjcmlwdD4=", "vbscript:msgbox(1)", "http://insecure.example/x", "ftp://h/x" })
            {
                var draftId = SeedDraft(ctx, "DEPT-A");
                var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                    new SubmitContributionCommand { DraftId = draftId, InlineContent = "x", SourceFileLink = bad });
                t.Check($"Schéma non autorisé rejeté : {bad}", result.Failure == FailureKind.Validation);
            }
        }

        // Scenario [serveur] : bornage de longueur (> 2048) rejeté.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var tooLong = "https://x/" + new string('a', SourceFileLinkValidator.MaxLength);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "x", SourceFileLink = tooLong });
            t.Check("Lien trop long (> 2048) → rejeté", result.Failure == FailureKind.Validation && result.Field == "sourceFileLink");
        }

        // Scenario [serveur] : chemin local (file:/UNC) REFUSÉ en posture Production (défaut fail-safe).
        {
            var ctx = new TestContext(); // défaut = https only (Production)
            foreach (var local in new[] { @"file:///C:/dev/brief.docx", @"\\srv-fichiers\SG\brief.docx" })
            {
                var draftId = SeedDraft(ctx, "DEPT-A");
                var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                    new SubmitContributionCommand { DraftId = draftId, InlineContent = "x", SourceFileLink = local });
                t.Check($"Chemin local refusé en Production : {local}", result.Failure == FailureKind.Validation);
            }
        }

        // Scenario [serveur] : chemin local (file:/UNC) ACCEPTÉ et stocké tel quel en NonProduction (dev).
        {
            var devCtx = new TestContext(linkPolicy: new FixedLinkSchemePolicy(allowLocalFileScheme: true));
            const string local = @"\\srv-fichiers\SG\Documents\brief.docx";
            var draftId = SeedDraft(devCtx, "DEPT-A");
            var result = devCtx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "x", SourceFileLink = local });
            t.Check("Chemin UNC accepté en NonProduction (dev)", result.Success);
            t.Check("Chemin local stocké tel quel", result.Value!.SourceFileLink == local);

            var draftId2 = SeedDraft(devCtx, "DEPT-B");
            var result2 = devCtx.Module.Contribution.Submit(TestContext.Contributor("DEPT-B"),
                new SubmitContributionCommand { DraftId = draftId2, InlineContent = "x", SourceFileLink = "file:///C:/dev/brief.docx" });
            t.Check("file:/// accepté en NonProduction (dev)", result2.Success);
        }

        // Scenario [serveur] IM5 : un LIEN SOURCE SEUL (ni contenu inline ni pièce jointe) est RECEVABLE.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            const string link = "https://contoso.sharepoint.com/sites/SG/Documents/only-link.docx";
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, SourceFileLink = link }); // aucun InlineContent, aucune PJ

            t.Check("Lien source seul → soumission recevable (IM5)", result.Success);
            t.Check("Lien renvoyé dans l'accusé", result.Value!.SourceFileLink == link);
            var contribution = ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single();
            t.Check("Lien source seul stocké tel quel", contribution.SourceFileLink == link);
            t.Check("Saisie du lien journalisée (ContributionLinkSet)", ctx.Audit.Has("ContributionLinkSet", "Recorded"));
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft passé en Submitted (lien source seul)", draft.Status == DraftStatus.Submitted);
        }

        // Scenario [serveur] IM5 : rien du tout (ni contenu, ni PJ, ni lien) → toujours REFUSÉ (422).
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId });
            t.Check("Aucun des trois inputs → refusé (Validation)", result.Failure == FailureKind.Validation);
            t.Check("Champ d'erreur = content", result.Field == "content");
        }

        // Scenario [serveur] État Vide : aucun lien → succès, aucun ContributionLinkSet journalisé.
        {
            var ctx = new TestContext();
            var draftId = SeedDraft(ctx);
            var result = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "Sans lien." });
            t.Check("Sans lien → succès", result.Success);
            t.Check("Aucun lien stocké", ctx.ContributionStore.ForDraft(DraftId.Of(draftId)).Single().SourceFileLink is null);
            t.Check("Aucun accusé de lien renvoyé", result.Value!.SourceFileLink is null);
            t.Check("Aucun événement ContributionLinkSet (champ optionnel absent)", !ctx.Audit.Has("ContributionLinkSet", "Recorded"));
        }
    }
}

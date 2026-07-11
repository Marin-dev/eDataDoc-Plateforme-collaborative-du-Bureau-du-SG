using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>
/// US-046 — Lien / chemin de fichier sur la version d'un Document (BC-04, DEC-0109). Le champ suit la
/// version (US-054) : assemblage (US-041) et upload (US-042) portent leur propre lien, validé par le
/// MÊME validateur partagé (liste blanche), stocké tel quel, journalisé (VersionLinkSet), avec abuse cases.
/// </summary>
public static class Us046SourceFileLinkTests
{
    private static UploadFinalDocumentCommand UploadCmd(string? link) => new()
    {
        MissionId = TestContext.Mission,
        DocumentType = DocumentType.BriefingNote,
        File = new IncomingFinalDocument("briefing.docx", "application/octet-stream", 2048, "upload://briefing.docx"),
        Classification = ConfidentialityLevel.Confidential,
        SourceFileLink = link,
    };

    public static void Run(TestRunner t)
    {
        t.Section("US-046 — Lien fichier sur version de document");

        // Scenario [assemblage] : URL https stockée telle quelle + journalisée + exposée en consultation.
        {
            var ctx = new TestContext();
            var ids = ctx.SeedContributions(2);
            const string link = "https://contoso.sharepoint.com/sites/SG/final/brief-v1.docx";
            var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                ContributionIds = ids,
                SourceFileLink = link,
            });
            t.Check("Assemblage avec lien https → succès", result.Success);
            t.Check("Lien renvoyé dans l'accusé", result.Value!.SourceFileLink == link);
            t.Check("Saisie du lien journalisée (VersionLinkSet)", ctx.Audit.Has("VersionLinkSet", "Recorded"));

            // Exposé en lecture (consultation de la version faisant foi).
            var view = ctx.Module.Consultation.OpenVersion(TestContext.Advisor(), result.Value!.FinalDocId, result.Value!.VersionId);
            t.Check("Lien exposé en consultation (stocké tel quel)", view.Success && view.Value!.SourceFileLink == link);
        }

        // Scenario [upload] : URL https stockée telle quelle + journalisée.
        {
            var ctx = new TestContext();
            const string link = "https://contoso.sharepoint.com/sites/SG/upload/brief.docx";
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), UploadCmd(link));
            t.Check("Upload avec lien https → succès", result.Success);
            t.Check("Lien stocké tel quel dans l'accusé", result.Value!.SourceFileLink == link);
            t.Check("VersionLinkSet journalisé", ctx.Audit.Has("VersionLinkSet", "Recorded"));
        }

        // Scenario [upload] ABUSE : javascript: rejeté (422), aucune version stockée.
        {
            var ctx = new TestContext();
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), UploadCmd("javascript:alert(1)"));
            t.Check("javascript: → rejeté (Validation 422)", result.Failure == FailureKind.Validation);
            t.Check("Champ = sourceFileLink", result.Field == "sourceFileLink");
            t.Check("Aucune version stockée (lien dangereux)", ctx.Store.Count == 0);
        }

        // Scenario [assemblage] ABUSE : schémas hors liste rejetés (data:, vbscript:, http en clair).
        {
            var ctx = new TestContext();
            var ids = ctx.SeedContributions(1);
            foreach (var bad in new[] { "data:text/html,<script>", "vbscript:msgbox(1)", "http://insecure/x" })
            {
                var result = ctx.Module.Assembly.Assemble(TestContext.Advisor(), new AssembleDocumentCommand
                {
                    MissionId = TestContext.Mission,
                    DocumentType = DocumentType.BriefingNote,
                    ContributionIds = ids,
                    SourceFileLink = bad,
                });
                t.Check($"Schéma non autorisé rejeté : {bad}", result.Failure == FailureKind.Validation);
            }
            t.Check("Aucun document créé par un lien dangereux", ctx.Store.Count == 0);
        }

        // Scenario [upload] : chemin local (file:/UNC) refusé en Production, accepté en NonProduction (dev).
        {
            var prod = new TestContext(); // https only
            var refused = prod.Module.Upload.Upload(TestContext.Advisor(), UploadCmd(@"\\srv\SG\brief.docx"));
            t.Check("UNC refusé en Production", refused.Failure == FailureKind.Validation);

            var dev = new TestContext(linkPolicy: new FixedLinkSchemePolicy(allowLocalFileScheme: true));
            var accepted = dev.Module.Upload.Upload(TestContext.Advisor(), UploadCmd(@"\\srv\SG\brief.docx"));
            t.Check("UNC accepté en NonProduction (dev)", accepted.Success && accepted.Value!.SourceFileLink == @"\\srv\SG\brief.docx");
        }

        // Scenario [upload] État Vide : aucun lien → succès, aucun VersionLinkSet journalisé.
        {
            var ctx = new TestContext();
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), UploadCmd(null));
            t.Check("Sans lien → succès", result.Success);
            t.Check("Aucun lien dans l'accusé", result.Value!.SourceFileLink is null);
            t.Check("Aucun événement VersionLinkSet", !ctx.Audit.Has("VersionLinkSet", "Recorded"));
        }

        // Scenario [US-054] : le lien SUIT la version — une 2e version (upload) porte son propre lien.
        {
            var ctx = new TestContext();
            var v1 = ctx.Module.Upload.Upload(TestContext.Advisor(), UploadCmd("https://x/v1.docx"));
            var v2 = ctx.Module.Upload.Upload(TestContext.Advisor(), UploadCmd("https://x/v2.docx"));
            t.Check("v1 et v2 réussis", v1.Success && v2.Success);
            t.Check("v2 porte son propre lien (distinct de v1)",
                v2.Value!.SourceFileLink == "https://x/v2.docx" && v2.Value!.Ordinal == 2);
            var openV1 = ctx.Module.Consultation.OpenVersion(TestContext.Advisor(), v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("v1 conserve son lien d'origine (immuabilité)", openV1.Success && openV1.Value!.SourceFileLink == "https://x/v1.docx");
        }
    }
}

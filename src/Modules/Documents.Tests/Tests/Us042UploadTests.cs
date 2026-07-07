using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>US-042 — Uploader manuellement un Final Document.</summary>
public static class Us042UploadTests
{
    private static UploadFinalDocumentCommand Cmd(string filename, long size, string mission = TestContext.Mission,
        ConfidentialityLevel classification = ConfidentialityLevel.Confidential) =>
        new()
        {
            MissionId = mission,
            DocumentType = DocumentType.BriefingNote,
            File = new IncomingFinalDocument(filename, "application/octet-stream", size, $"upload://{filename}"),
            Classification = classification,
        };

    public static void Run(TestRunner t)
    {
        t.Section("US-042 — Uploader manuellement un Final Document");

        // Scenario: Upload nominal d'un Final Document valide (antimalware OK → stocké, origin = Uploaded).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), Cmd("briefing.docx", 2048));
            t.Check("Upload réussi", result.Success);
            t.Check("Origine = Uploaded", result.Value!.Origin == DocumentOrigin.Uploaded);
            t.Check("Devient version faisant foi", result.Value!.IsCurrentSourceOfTruth);
            t.Check("Upload journalisé", ctx.Audit.Has("FinalDocumentUploaded", "Recorded"));
            t.Check("Un document committé", ctx.Store.Count == 1);
        }

        // Scenario: Etat Erreur - type non autorisé (rejeté avant stockage).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), Cmd("macro.exe", 2048));
            t.Check("Type non autorisé → rejet (message clair)", result.Failure == FailureKind.Validation);
            t.Check("Aucun stockage", ctx.Store.Count == 0);
            t.Check("Rejet journalisé (Blocked)", ctx.Audit.HasBlocked("FinalDocumentUploadBlocked"));
        }

        // Scenario: Etat Erreur - fichier trop volumineux (au-delà de la limite).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), Cmd("gros.pdf", 200L * 1024 * 1024));
            t.Check("Fichier trop volumineux → rejeté avant stockage", result.Failure == FailureKind.Validation);
            t.Check("Aucun stockage", ctx.Store.Count == 0);
        }

        // Scenario: Abuse AB-07 - fichier malveillant déguisé (.docx) détecté par l'antimalware.
        {
            var maliciousScanner = new AlwaysMaliciousScanner();
            var ctx = new TestContext(maliciousScanner);
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), Cmd("brief.docx", 2048));
            t.Check("Fichier malveillant → rejeté", !result.Success);
            t.Check("Rejeté AVANT stockage", ctx.Store.Count == 0);
            t.Check("Evénement journalisé (Blocked)", ctx.Audit.HasBlocked("FinalDocumentUploadBlocked"));
        }

        // Scenario: Permission refusée - upload sur mission non habilitée.
        {
            var ctx = new TestContext();
            // M9 n'est pas dans l'allow-list → refusée par défaut (fail-closed, R-G5-06 / DEC-0079).
            var result = ctx.Module.Upload.Upload(TestContext.Advisor(), Cmd("brief.docx", 2048, mission: "M9"));
            t.Check("Mission non habilitée → refus", result.Failure == FailureKind.Forbidden);
            t.Check("Refus journalisé", ctx.Audit.HasDenied("FinalDocumentUploaded"));
        }

        // Scenario: Permission refusée - rôle non pivot (P04).
        {
            var ctx = new TestContext();
            var result = ctx.Module.Upload.Upload(TestContext.Contributor(), Cmd("brief.docx", 2048));
            t.Check("Rôle non-P03 → 403", result.Failure == FailureKind.Forbidden);
        }
    }

    /// <summary>Scanner de test simulant un antimalware POSITIF (fichier malveillant) — AB-07.</summary>
    private sealed class AlwaysMaliciousScanner : IFinalDocumentScanner
    {
        public FileScanResult Scan(IncomingFinalDocument file) => FileScanResult.Rejected("Antimalware:positive");
    }
}

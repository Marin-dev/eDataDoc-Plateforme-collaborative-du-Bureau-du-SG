using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Tests.Tests;

/// <summary>
/// US-045 (ADR-030) — Aperçu STRUCTURÉ d'une version consolidée : contenu texte des contributions dans
/// l'ordre d'assemblage, liste des sources, marqueur « version faisant foi » (R-FIN-01), garde de lecture
/// serveur (US-003) + cloisonnement C2/C3, neutralisation au sink (texte transporté inerte), aucun appel
/// binaire externe (G0 q8).
/// </summary>
public static class Us045StructuredPreviewTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-045 — Aperçu structuré de la version consolidée (ADR-030)");

        // Scenario [serveur] : contenu texte des contributions, en sections, DANS L'ORDRE d'assemblage + sources.
        {
            var ctx = new TestContext();
            ctx.Catalog.Add(TestContext.Mission, "CON-A", "DeptA", contentRef: "Texte de la Direction A", deliverableLabel: "Note A");
            ctx.Catalog.Add(TestContext.Mission, "CON-B", "DeptB", contentRef: "Texte de la Direction B", deliverableLabel: "Note B");
            ctx.Catalog.Add(TestContext.Mission, "CON-C", "DeptC", contentRef: "Texte de la Direction C", deliverableLabel: "Note C");
            // Ordre d'assemblage volontairement C, A, B.
            var doc = ctx.Assemble(contributionIds: new[] { "CON-C", "CON-A", "CON-B" });

            var preview = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), TestContext.Mission, doc.Value!.FinalDocId, doc.Value!.VersionId);

            t.Check("Aperçu réussi (P03 habilité)", preview.Success);
            t.Check("3 sections rendues", preview.Value!.Sections.Count == 3);
            t.Check("Section 1 = contenu Direction C (ordre d'assemblage)", preview.Value!.Sections[0].Text == "Texte de la Direction C");
            t.Check("Section 2 = contenu Direction A", preview.Value!.Sections[1].Text == "Texte de la Direction A");
            t.Check("Section 3 = contenu Direction B", preview.Value!.Sections[2].Text == "Texte de la Direction B");
            t.Check("Ordre des sections croissant (1,2,3)",
                preview.Value!.Sections[0].Order == 1 && preview.Value!.Sections[1].Order == 2 && preview.Value!.Sections[2].Order == 3);
            t.Check("En-tête de section = Direction source", preview.Value!.Sections[0].DepartmentCode == "DeptC");
            t.Check("Liste des sources = 3 contributions dans l'ordre",
                preview.Value!.Sources.Count == 3
                && preview.Value!.Sources[0].ContributionId == "CON-C"
                && preview.Value!.Sources[1].ContributionId == "CON-A"
                && preview.Value!.Sources[2].ContributionId == "CON-B");
            t.Check("Accès à l'aperçu journalisé (qui/quand/version, pas le contenu)", ctx.Audit.Has("PreviewOpened", "Recorded"));
        }

        // Scenario [serveur] : marqueur « version faisant foi » UNIQUEMENT sur la version faisant foi (signée + courante).
        {
            var ctx = new TestContext();
            var doc = ctx.Assemble(); // courante mais NON signée → pas encore faisant foi

            var beforeSign = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), TestContext.Mission, doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("Version figée en attente d'approbation → PAS « faisant foi »", beforeSign.Value!.IsSourceOfTruth == false);

            ctx.MarkSigned(doc.Value!.FinalDocId, doc.Value!.VersionId); // retour BC-05 (R-SGN-02)
            var afterSign = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), TestContext.Mission, doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("Version courante ET signée → marqueur « faisant foi »", afterSign.Value!.IsSourceOfTruth);
        }

        // Scenario [serveur] : le marqueur n'apparaît PAS sur une version supersédée (US-061 cohérence).
        {
            var ctx = new TestContext();
            var v1 = ctx.Assemble();
            ctx.MarkSigned(v1.Value!.FinalDocId, v1.Value!.VersionId);
            // v2 supersède v1 (même clé) — v1 n'est plus courante.
            var v2 = ctx.Assemble(contributionIds: ctx.SeedContributions(1, department: "DeptZ"));

            var previewV1 = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), TestContext.Mission, v1.Value!.FinalDocId, v1.Value!.VersionId);
            t.Check("v1 supersédée → aucun marqueur « faisant foi »", previewV1.Value!.IsSourceOfTruth == false);
        }

        // Scenario [serveur] : contribution contenant du HTML/script → texte transporté INERTE (neutralisé au sink).
        {
            var ctx = new TestContext();
            const string payload = "Budget <script>alert('xss')</script> & <img src=x onerror=alert(1)> fin.";
            ctx.Catalog.Add(TestContext.Mission, "CON-XSS", "DeptA", contentRef: payload);
            var doc = ctx.Assemble(contributionIds: new[] { "CON-XSS" });

            var preview = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), TestContext.Mission, doc.Value!.FinalDocId, doc.Value!.VersionId);
            // Le read model ne transporte que du TEXTE (chaîne inerte), verbatim : aucune exécution possible ;
            // l'échappement est la responsabilité du SINK (front). Le serveur ne fabrique jamais de HTML actif.
            t.Check("Texte d'injection transporté verbatim (chaîne inerte)", preview.Value!.Sections[0].Text == payload);
        }

        // Scenario [serveur] : aucune section (version uploadée sans contributions sources) → état Vide.
        {
            var ctx = new TestContext();
            var uploaded = ctx.Module.Upload.Upload(TestContext.Advisor(), new UploadFinalDocumentCommand
            {
                MissionId = TestContext.Mission,
                DocumentType = DocumentType.BriefingNote,
                Classification = ConfidentialityLevel.Confidential,
                File = new IncomingFinalDocument("brief.docx", "application/vnd.openxmlformats", 1024, "upload://brief"),
            });

            var preview = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), TestContext.Mission, uploaded.Value!.FinalDocId, uploaded.Value!.VersionId);
            t.Check("Version sans contenu consolidé → aperçu Ok avec 0 section (état Vide front)",
                preview.Success && preview.Value!.Sections.Count == 0 && preview.Value!.Sources.Count == 0);
        }

        // Scenario [serveur] : PERMISSION REFUSÉE — rôle sans capacité de lecture → refus NEUTRE sans fuite.
        {
            var ctx = new TestContext();
            var doc = ctx.Assemble();

            // P04 (contributeur) n'a PAS la capacité ReadDocument (matrice BC-08) → refus NEUTRE (NotFound),
            // indistinguable d'une ressource absente (non-divulgation) ; la tentative est journalisée.
            var denied = ctx.Module.Preview.GetPreview(
                TestContext.Contributor(), TestContext.Mission, doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("Rôle non habilité → refus neutre (NotFound, sans révéler l'existence)", denied.Failure == FailureKind.NotFound);
            t.Check("Refus d'aperçu journalisé", ctx.Audit.HasDenied("PreviewOpened"));
        }

        // Scenario [serveur] : PERMISSION REFUSÉE — contenu C3 sans habilitation → refus neutre.
        {
            var ctx = new TestContext();
            var c3 = ctx.SeedContributions(1, classification: ConfidentialityLevel.HighlyConfidential, department: "FIN");
            var doc = ctx.Assemble(type: DocumentType.KeyIssues, contributionIds: c3);

            // P01 a ReadDocument mais PAS l'habilitation C3 (ACL BC-08) → refus neutre (cloisonnement C3).
            var denied = ctx.Module.Preview.GetPreview(
                TestContext.Sgl(), TestContext.Mission, doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("C3 sans habilitation → refus neutre (cloisonnement C3)", denied.Failure == FailureKind.NotFound);

            // P06 habilité C3 sur FIN → aperçu autorisé.
            ctx.Confidentiality.Grant(new ConfidentialityEntitlement(Role.P06_MissionHRFinance, Department.Of("FIN"), ConfidentialityLevel.HighlyConfidential));
            var allowed = ctx.Module.Preview.GetPreview(
                TestContext.MissionHrFinance(), TestContext.Mission, doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("P06 habilité C3 → aperçu autorisé", allowed.Success);
        }

        // Scenario [serveur] : décalage mission ↔ document → refus neutre (aucun oracle d'existence).
        {
            var ctx = new TestContext();
            var doc = ctx.Assemble();
            var mismatch = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), "MIS-AUTRE", doc.Value!.FinalDocId, doc.Value!.VersionId);
            t.Check("Mission ne correspondant pas au document → NotFound neutre", mismatch.Failure == FailureKind.NotFound);
        }

        // Scenario [serveur] : version inconnue dans un document existant → NotFound neutre.
        {
            var ctx = new TestContext();
            var doc = ctx.Assemble();
            var unknown = ctx.Module.Preview.GetPreview(
                TestContext.Advisor(), TestContext.Mission, doc.Value!.FinalDocId, "VER-INEXISTANTE");
            t.Check("Version inconnue → NotFound neutre", unknown.Failure == FailureKind.NotFound);
        }
    }
}

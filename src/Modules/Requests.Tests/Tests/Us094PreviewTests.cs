using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>
/// US-094 (ADR-034) — Aperçu d'une contribution INDIVIDUELLE au moment du contrôle (grain contribution). Prouve :
/// le texte INTÉGRAL (au-delà de l'extrait 280 car. de la file), les MÉTADONNÉES des pièces jointes (nom/type/
/// taille) et le lien source US-046 sont projetés à un P03 habilité, la consultation étant journalisée ; les MÊMES
/// gardes que la file de révision s'appliquent : P04/P05 → 403 journalisé ; hors périmètre / autre mission /
/// introuvable → 404 NEUTRE (aucun oracle) ; la référence de stockage interne <c>ContentRef</c> n'est JAMAIS
/// exposée (ADR-034 §Contrainte de sécurité). Niveau 2 (rendu binaire) hors scope : aucun flux d'octets.
/// </summary>
public static class Us094PreviewTests
{
    /// <summary>Référence de stockage INTERNE (non validée US-046) : sentinelle prouvant qu'elle ne fuite jamais.</summary>
    private const string InternalContentRefSentinel = "m365://internal-storage/DO-NOT-LEAK-secret-ref";

    /// <summary>Texte long (> 280 car.) : prouve que l'aperçu porte le texte INTÉGRAL, pas l'extrait tronqué.</summary>
    private const string FullText =
        "Analyse budgétaire détaillée de la Direction A. " +
        "Section 1 — contexte macro-économique et hypothèses retenues pour l'exercice à venir. " +
        "Section 2 — ventilation par ligne, écarts vs prévision, et points d'attention à arbitrer. " +
        "Section 3 — recommandations opérationnelles et calendrier de mise en œuvre proposé au bureau du SG.";

    private static (TestContext ctx, string contributionId) SeedSubmittedWithAttachments(string dept = "DEPT-A")
    {
        var ctx = new TestContext();
        var created = ctx.CreateRequest(TestContext.DataDoc(), dept);
        var draftId = created.Value!.DraftFor(Department.Of(dept))!.Id.Value;
        var receipt = ctx.Module.Contribution.Submit(TestContext.Contributor(dept),
            new SubmitContributionCommand
            {
                DraftId = draftId,
                InlineContent = FullText,
                Attachments = new[]
                {
                    new IncomingAttachment("brief.docx", "application/vnd.openxmlformats", 2048, InternalContentRefSentinel),
                    new IncomingAttachment("annexe.pdf", "application/pdf", 512, InternalContentRefSentinel + "-2"),
                },
                // Lien source SharePoint (https autorisé par la politique Production par défaut du contexte de test).
                SourceFileLink = "https://sharepoint.example/sites/mission/brief.docx",
            });
        return (ctx, receipt.Value!.ContributionId);
    }

    public static void Run(TestRunner t)
    {
        t.Section("US-094 — Aperçu d'une contribution au contrôle (ADR-034, Niveau 1)");

        // Scenario [serveur] : aperçu nominal → texte INTÉGRAL + métadonnées PJ + lien source, consultation tracée.
        {
            var (ctx, contributionId) = SeedSubmittedWithAttachments();
            var result = ctx.Module.Review.GetContributionPreview(TestContext.DataDoc(), "MIS-001", contributionId);
            t.Check("Aperçu rendu au P03 habilité (200)", result.Success);

            var preview = result.Value!;
            t.Check("Texte INTÉGRAL projeté (pas l'extrait 280 car.)",
                preview.FullContent == FullText && preview.FullContent.Length > 280);
            t.Check("2 pièces jointes listées (métadonnées)", preview.Attachments.Count == 2);
            t.Check("Métadonnées PJ : nom + type + taille portés",
                preview.Attachments[0] is { Filename: "brief.docx", ContentType: "application/vnd.openxmlformats", SizeBytes: 2048 }
                && preview.Attachments[1] is { Filename: "annexe.pdf", ContentType: "application/pdf", SizeBytes: 512 });
            t.Check("Lien source US-046 exposé (seul lien affichable)",
                preview.SourceFileLink == "https://sharepoint.example/sites/mission/brief.docx");
            t.Check("Consultation journalisée en lecture (append-only)",
                ctx.Audit.Has("ContributionPreviewOpened", "Recorded"));
        }

        // Scenario [abuse — SÉCURITÉ] : la référence de stockage interne ContentRef n'est JAMAIS exposée (ADR-034).
        {
            var (ctx, contributionId) = SeedSubmittedWithAttachments();
            var preview = ctx.Module.Review.GetContributionPreview(TestContext.DataDoc(), "MIS-001", contributionId).Value!;
            var leaks = preview.Attachments.Any(a =>
                a.Filename.Contains("DO-NOT-LEAK") || a.ContentType.Contains("DO-NOT-LEAK")
                || a.Filename == InternalContentRefSentinel || a.ContentType == InternalContentRefSentinel);
            t.Check("ContentRef (référence de stockage interne) JAMAIS présent dans l'aperçu",
                !leaks && (preview.SourceFileLink is null || !preview.SourceFileLink.Contains("DO-NOT-LEAK")));
        }

        // Scenario [serveur] : aperçu d'une contribution SANS texte ni PJ n'est pas atteignable ici (une contribution
        // exige un contenu). On prouve l'état « vide de PJ » : contribution texte seul → 0 pièce jointe (état Vide front).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            var receipt = ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "Contribution sans pièce jointe." });
            var preview = ctx.Module.Review.GetContributionPreview(
                TestContext.DataDoc(), "MIS-001", receipt.Value!.ContributionId).Value!;
            t.Check("Contribution texte seul → aucune pièce jointe (état Vide de PJ)",
                preview.Attachments.Count == 0 && preview.SourceFileLink is null);
        }

        // Scenario [abuse] : un contributeur (P04) tente d'ouvrir l'aperçu de contrôle → 403 serveur + journalisé.
        {
            var (ctx, contributionId) = SeedSubmittedWithAttachments();
            var result = ctx.Module.Review.GetContributionPreview(TestContext.Contributor("DEPT-A"), "MIS-001", contributionId);
            t.Check("Contributeur (P04) → 403 neutre", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative P04 journalisée", ctx.Audit.HasDenied("PreviewContribution"));
        }

        // Scenario [abuse] : un Support/Coordinator (P05) tente d'ouvrir l'aperçu de contrôle → 403 serveur + journalisé.
        {
            var (ctx, contributionId) = SeedSubmittedWithAttachments();
            var result = ctx.Module.Review.GetContributionPreview(TestContext.Coordinator(), "MIS-001", contributionId);
            t.Check("Support (P05) → 403 neutre (ne consulte pas la file de révision)", result.Failure == FailureKind.Forbidden);
            t.Check("Tentative P05 journalisée", ctx.Audit.HasDenied("PreviewContribution"));
        }

        // Scenario [serveur] : cloisonnement — un P03 dont la portée ne couvre PAS la Department → 404 NEUTRE + journalisé.
        {
            var (ctx, contributionId) = SeedSubmittedWithAttachments("DEPT-A");
            var restrictedP03 = new AccessProfile("P03-RESTRICT", Role.P03_DSG,
                PermissionScope.ForDepartments(Department.Of("DEPT-OTHER"))); // ne couvre pas DEPT-A
            var result = ctx.Module.Review.GetContributionPreview(restrictedP03, "MIS-001", contributionId);
            t.Check("P03 hors périmètre Department → 404 NEUTRE (non-divulgation)", result.Failure == FailureKind.NotFound);
            t.Check("Refus hors périmètre journalisé", ctx.Audit.HasDenied("PreviewContribution"));
        }

        // Scenario [serveur] : accès direct avec une MAUVAISE mission → 404 NEUTRE (aucun oracle d'existence).
        {
            var (ctx, contributionId) = SeedSubmittedWithAttachments();
            var result = ctx.Module.Review.GetContributionPreview(TestContext.DataDoc(), "MIS-999", contributionId);
            t.Check("Mission incohérente → 404 neutre (aucune fuite de la mission réelle)", result.Failure == FailureKind.NotFound);
        }

        // Scenario [serveur] : contributionId inconnu → 404 NEUTRE (introuvable indistinct d'un hors périmètre).
        {
            var (ctx, _) = SeedSubmittedWithAttachments();
            var result = ctx.Module.Review.GetContributionPreview(TestContext.DataDoc(), "MIS-001", "CON-INEXISTANT");
            t.Check("Contribution introuvable → 404 neutre", result.Failure == FailureKind.NotFound);
        }
    }
}

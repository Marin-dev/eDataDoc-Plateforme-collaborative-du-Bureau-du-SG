using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-031 — Consulter mes demandes reçues dans le Request Centre [int. BC-08].</summary>
public static class Us031RequestCentreTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-031 — Request Centre (cloisonnement Department)");

        // Scenario: Consultation nominale - uniquement les demandes de MA Department (R-INP-06).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A", "DEPT-B");
            var list = ctx.Module.RequestCentre.ListMyRequests(TestContext.Contributor("DEPT-A"));

            t.Check("Lecture réussie", list.Success);
            t.Check("Seules les demandes de Department A visibles", list.Value!.All(i => i.DepartmentCode == "DEPT-A"));
            t.Check("Aucune demande de Department B", list.Value!.All(i => i.DepartmentCode != "DEPT-B"));
            t.Check("Chaque ligne porte statut + échéance + lien Draft",
                list.Value!.All(i => i.SendBy != default && !string.IsNullOrEmpty(i.DraftId)));
        }

        // Scenario: État Vide - aucune demande reçue pour ma Department.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-B");
            var list = ctx.Module.RequestCentre.ListMyRequests(TestContext.Contributor("DEPT-A"));
            t.Check("Aucune demande adressée à A → liste vide (état Vide)", list.Success && list.Value!.Count == 0);
        }

        // Scenario: Abuse AB-01 - voir une demande d'une autre Department par identifiant → non-divulgation.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-B");
            var draftBId = created.Value!.DraftFor(Department.Of("DEPT-B"))!.Id.Value;

            var direct = ctx.Module.RequestCentre.GetMyDraft(TestContext.Contributor("DEPT-A"), draftBId);
            t.Check("Accès direct au Draft de B par A → NotFound neutre (rien ne révèle l'existence)",
                direct.Failure == FailureKind.NotFound);
            // R-AUDIT-02 : le refus de LECTURE (IDOR direct hors périmètre) est désormais JOURNALISÉ
            // (qui/quand/ressource/verdict=Denied), tout en gardant une réponse 404 neutre (non-divulgation).
            t.Check("Refus de lecture (IDOR direct) journalisé (Denied)",
                ctx.Audit.HasDenied("InputRequestReadDenied"));
        }

        // Scenario: Non-divulgation - un draft VRAIMENT absent ne journalise AUCUN refus (rien à refuser).
        {
            var ctx = new TestContext();
            var absent = ctx.Module.RequestCentre.GetMyDraft(TestContext.Contributor("DEPT-A"), "DRF-INEXISTANT");
            t.Check("Draft absent → NotFound neutre (identique à hors périmètre)", absent.Failure == FailureKind.NotFound);
            t.Check("Aucun refus journalisé pour un draft inexistant (pas de ressource)",
                !ctx.Audit.HasDenied("InputRequestReadDenied"));
        }

        // Scenario: Accès nominal au détail de MON Draft → autorisé + journalisé.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftAId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;

            var direct = ctx.Module.RequestCentre.GetMyDraft(TestContext.Contributor("DEPT-A"), draftAId);
            t.Check("Accès à mon propre Draft → autorisé", direct.Success);
            t.Check("Accès journalisé (qui, quand, quelle InputRequest)", ctx.Audit.Has("InputRequestAccessed", "Recorded"));
        }

        // Scenario: Draft annulé - disparaît des vues actives (US-035).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            ctx.Module.Lifecycle.CancelDraft(TestContext.DataDoc(), draftId);

            var list = ctx.Module.RequestCentre.ListMyRequests(TestContext.Contributor("DEPT-A"));
            t.Check("Draft annulé → absent des vues actives", list.Value!.Count == 0);
        }

        // Scenario (US-039 / R-COHSWEEP-01) : le Request Centre projette le verdict de révision de la contribution.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "contenu" });

            var before = ctx.Module.RequestCentre.ListMyRequests(TestContext.Contributor("DEPT-A"));
            t.Check("Contribution soumise non validée → reviewStatus = PendingReview",
                before.Value!.Single().ReviewStatus == ContributionReviewStatus.PendingReview);

            ctx.Module.Review.ValidateContribution(TestContext.DataDoc(), draftId);
            var after = ctx.Module.RequestCentre.ListMyRequests(TestContext.Contributor("DEPT-A"));
            t.Check("Après validation par le DataDoc → reviewStatus = Validated",
                after.Value!.Single().ReviewStatus == ContributionReviewStatus.Validated);
        }

        // Scenario: État Erreur - service de lecture indisponible.
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            ctx.RequestStore.SimulateReadUnavailable = true;
            var list = ctx.Module.RequestCentre.ListMyRequests(TestContext.Contributor("DEPT-A"));
            t.Check("Lecture indisponible → état Erreur (réessayer)", list.Failure == FailureKind.Unavailable);
        }

        // Scenario: Permission refusée - rôle non contributeur (message neutre).
        {
            var ctx = new TestContext();
            ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var list = ctx.Module.RequestCentre.ListMyRequests(TestContext.DataDoc());
            t.Check("Rôle non-P04 → permission refusée (neutre)", list.Failure == FailureKind.Forbidden);
        }
    }
}

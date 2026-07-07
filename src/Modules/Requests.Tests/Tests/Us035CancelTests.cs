using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Tests.Tests;

/// <summary>US-035 — Annuler une demande ou un draft sans suppression physique.</summary>
public static class Us035CancelTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-035 — Annuler sans suppression physique");

        // Scenario: Annulation nominale d'un Draft (Pending → CancelledByDataDoc, R-INP-03).
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;

            var result = ctx.Module.Lifecycle.CancelDraft(TestContext.DataDoc(), draftId, "Doublon");
            t.Check("Annulation réussie", result.Success);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft passé en CancelledByDataDoc", draft.Status == DraftStatus.CancelledByDataDoc);
            t.Check("Aucune suppression physique (la demande reste présente)", ctx.RequestStore.Count == 1);
            t.Check("Annulation journalisée", ctx.Audit.Has("RequestCancelledByDataDoc", "Recorded"));
        }

        // Scenario: Annulation possible depuis Submitted ; Contribution conservée mais non sélectionnable.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            ctx.Module.Contribution.Submit(TestContext.Contributor("DEPT-A"),
                new SubmitContributionCommand { DraftId = draftId, InlineContent = "contenu" });

            var result = ctx.Module.Lifecycle.CancelDraft(TestContext.DataDoc(), draftId);
            t.Check("Annulation depuis Submitted autorisée", result.Success);
            var contributions = ctx.ContributionStore.ForDraft(DraftId.Of(draftId));
            t.Check("Contribution conservée pour l'audit", contributions.Count == 1);
            t.Check("Contribution non sélectionnable pour l'assemblage", contributions.All(c => !c.SelectableForAssembly));
        }

        // Scenario: Abuse - pas de suppression physique possible ; seule l'annulation tracée existe.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var requestId = created.Value!.Id;

            // Aucune API de suppression n'est exposée par le port (structurellement impossible) ;
            // après annulation, la donnée reste récupérable (conservation pour l'audit).
            ctx.Module.Lifecycle.CancelRequest(TestContext.DataDoc(), requestId.Value);
            var stillThere = ctx.RequestStore.TryGet(requestId, out _);
            t.Check("La demande annulée reste récupérable (conservation, pas de purge)", stillThere);
            t.Check("Annulation de la demande journalisée", ctx.Audit.Has("RequestCancelledByDataDoc", "Recorded"));
        }

        // Scenario: Permission refusée - rôle non DataDoc (P04) → 403, rien modifié.
        {
            var ctx = new TestContext();
            var created = ctx.CreateRequest(TestContext.DataDoc(), "DEPT-A");
            var draftId = created.Value!.DraftFor(Department.Of("DEPT-A"))!.Id.Value;
            var result = ctx.Module.Lifecycle.CancelDraft(TestContext.Contributor("DEPT-A"), draftId);
            t.Check("Contributeur → 403", result.Failure == FailureKind.Forbidden);
            var draft = ctx.RequestStore.All().SelectMany(r => r.Drafts).Single(d => d.Id.Value == draftId);
            t.Check("Draft inchangé (Pending)", draft.Status == DraftStatus.Pending);
        }
    }
}

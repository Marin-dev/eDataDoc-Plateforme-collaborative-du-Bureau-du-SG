using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>US-038 — Cloisonnement inter-Department (garde-fou permanent) [INTÉGRATION BC-03].</summary>
public static class Us038CloisonnementTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-038 — Cloisonnement inter-Department (IDOR, recherche, notification)");

        // Contexte commun : contributeur Department A ; ressources Department B.
        static ResourceDescriptor DraftB() =>
            new("draft-b-42", "BC-03", Department.Of("DeptB"), ConfidentialityLevel.Confidential);
        static ResourceDescriptor RequestB() =>
            new("req-b-7", "BC-03", Department.Of("DeptB"), ConfidentialityLevel.PublicInternal);

        // Scenario: Abuse AB-01 — accès direct par identifiant (IDOR).
        {
            var ctx = new TestContext();
            var p04a = ctx.Profile("P04-A");
            var decision = ctx.Module.Guard.Authorize(p04a, AccessAction.ReadDraft, DraftB(), AccessPath.Direct);
            t.Check("IDOR direct → 403", decision.IsDenied);
            t.Check("IDOR direct → journalisé avec la voie d'accès Direct",
                ctx.Audit.Entries.Any(e => e.Outcome == "Denied" && e.Path == AccessPath.Direct));
        }

        // Scenario: Abuse AB-01 — accès par recherche (aucun résultat, rien n'indique l'existence).
        {
            var ctx = new TestContext();
            var p04a = ctx.Profile("P04-A");
            var index = new[] { RequestB(), DraftB() }; // ressources d'un autre Department dans l'index
            var visible = ctx.Module.Guard.FilterReadable(
                p04a, AccessAction.Search, index, r => r);
            t.Check("Recherche : aucune ressource d'un autre Department retournée", visible.Count == 0);
        }

        // Scenario: Abuse AB-01 — accès via notification (ressource non destinée).
        {
            var ctx = new TestContext();
            var p04a = ctx.Profile("P04-A");
            var decision = ctx.Module.Guard.Authorize(p04a, AccessAction.ReadInputRequest, RequestB(), AccessPath.Notification);
            t.Check("Notification non destinée → 403", decision.IsDenied);
            t.Check("Notification → journalisée (voie Notification)",
                ctx.Audit.Entries.Any(e => e.Outcome == "Denied" && e.Path == AccessPath.Notification));
        }

        // Scenario: Tentative de modification inter-Department.
        {
            var ctx = new TestContext();
            var p04a = ctx.Profile("P04-A");
            var modify = ctx.Module.Guard.Authorize(p04a, AccessAction.ModifyDraft, DraftB(), AccessPath.Api);
            var changeStatus = ctx.Module.Guard.Authorize(p04a, AccessAction.ChangeDraftStatus, DraftB(), AccessPath.Api);
            t.Check("Modification inter-Department → 403", modify.IsDenied);
            t.Check("Changement de Draft Status inter-Department → 403", changeStatus.IsDenied);
            t.Check("Tentative de modification journalisée", ctx.Audit.Has("ModifyDraft", "Denied"));
        }

        // Scenario: Non-divulgation par différence de réponse (existe-mais-interdit ≡ n'existe-pas).
        {
            var ctx = new TestContext();
            var p04a = ctx.Profile("P04-A");
            var existsButForbidden = ctx.Module.Guard.Authorize(p04a, AccessAction.ReadDraft, DraftB(), AccessPath.Direct);
            var doesNotExist = ctx.Module.Guard.Authorize(p04a, AccessAction.ReadDraft, resource: null, AccessPath.Direct);
            t.Check("Les deux cas renvoient un refus", existsButForbidden.IsDenied && doesNotExist.IsDenied);
            t.Check("Réponse de refus équivalente (même motif interne, aucun oracle)",
                existsButForbidden.Reason == doesNotExist.Reason);
        }
    }
}

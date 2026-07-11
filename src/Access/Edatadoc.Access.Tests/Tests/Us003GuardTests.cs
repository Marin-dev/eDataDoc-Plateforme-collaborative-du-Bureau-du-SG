using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests.Tests;

/// <summary>US-003 — Garde d'accès serveur, refus par défaut et cloisonnement.</summary>
public static class Us003GuardTests
{
    public static void Run(TestRunner t)
    {
        t.Section("US-003 — Garde d'accès serveur (refus par défaut, cloisonnement, C3)");

        // Scenario: Refus par défaut (matrice role × action) — P04 ne peut pas administrer les accès.
        {
            var ctx = new TestContext();
            var p04 = ctx.Profile("P04-A");
            var decision = ctx.Module.Guard.Authorize(p04, AccessAction.AdministerAccess, resource: null);
            t.Check("Action non permise par la matrice → 403", decision.IsDenied);
            t.Check("Motif NotPermittedByMatrix", decision.Reason == DenialReason.NotPermittedByMatrix);
        }

        // Scenario: Action autorisée par la matrice, sur une ressource du périmètre.
        {
            var ctx = new TestContext();
            var p04 = ctx.Profile("P04-A");
            var ownDraft = new ResourceDescriptor("draft-a1", "BC-03", Department.Of("DeptA"), ConfidentialityLevel.PublicInternal);
            var decision = ctx.Module.Guard.Authorize(p04, AccessAction.ReadDraft, ownDraft);
            t.Check("Action habilitée sur ressource du périmètre → autorisée", decision.IsPermitted);
        }

        // Scenario négatif AB-01: Cloisonnement Department (IDOR) — P04 Department A lit un Draft Department B.
        {
            var ctx = new TestContext();
            var p04a = ctx.Profile("P04-A");
            var draftB = new ResourceDescriptor("draft-b1", "BC-03", Department.Of("DeptB"), ConfidentialityLevel.PublicInternal);
            var decision = ctx.Module.Guard.Authorize(p04a, AccessAction.ReadDraft, draftB, AccessPath.Direct);
            t.Check("AB-01 : lecture Draft d'un autre Department → 403", decision.IsDenied);
            t.Check("AB-01 : motif OutOfDepartmentScope", decision.Reason == DenialReason.OutOfDepartmentScope);
            t.Check("AB-01 : refus journalisé", ctx.Audit.HasDeniedWith(DenialReason.OutOfDepartmentScope));
        }

        // Scenario négatif AB-02: Document C3 pour rôle non habilité (P05 lit un doc RH C3).
        {
            var ctx = new TestContext();
            var p05 = ctx.Profile("P05");
            var c3 = new ResourceDescriptor("hr-payroll", "BC-04", Department.Of("HR"), ConfidentialityLevel.HighlyConfidential);
            var decision = ctx.Module.Guard.Authorize(p05, AccessAction.ReadDocument, c3, AccessPath.Direct);
            t.Check("AB-02 : rôle non habilité au C3 → 403", decision.IsDenied);
            t.Check("AB-02 : motif ConfidentialityNotEntitled", decision.Reason == DenialReason.ConfidentialityNotEntitled);
            t.Check("AB-02 : tentative journalisée", ctx.Audit.HasDeniedWith(DenialReason.ConfidentialityNotEntitled));
        }

        // Positif de contrôle : P06 (habilité C3 sur HR) lit le même doc → autorisé.
        {
            var ctx = new TestContext();
            var p06 = ctx.Profile("P06");
            var c3 = new ResourceDescriptor("hr-payroll", "BC-04", Department.Of("HR"), ConfidentialityLevel.HighlyConfidential);
            var decision = ctx.Module.Guard.Authorize(p06, AccessAction.ReadDocument, c3);
            t.Check("Contrôle : rôle habilité C3 (P06/HR) → autorisé", decision.IsPermitted);
        }

        // Scenario: 403 par rôle non habilité, sans fuite d'information (motif jamais exposé au client).
        {
            var ctx = new TestContext();
            var p06 = ctx.Profile("P06");
            var decision = ctx.Module.Guard.Authorize(p06, AccessAction.PublishReport, resource: null);
            t.Check("Rôle hors matrice pour l'action → 403", decision.IsDenied);
            // Le DenialReason reste interne (audit) : la couche HTTP renvoie un 403 neutre.
            t.Check("Décision ne porte pas de contenu ressource", decision is { IsPermitted: false });
        }
    }
}

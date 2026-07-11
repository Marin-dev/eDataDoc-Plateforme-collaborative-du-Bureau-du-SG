using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests.Tests;

/// <summary>US-051 — Approuver / demander des changements / rejeter une version.</summary>
public static class Us051DecisionTests
{
    private static async Task<string> RequestMonoStep(TestContext ctx, string id = "FD-1", string version = "v1", string mission = "M1")
    {
        var view = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
        {
            Actor = TestContext.P03,
            Target = TestContext.FinalDoc(id, version, mission),
            Confidentiality = SignOffConfidentiality.Confidential,
        });
        return view.SignOffId;
    }

    public static async Task Run(TestRunner t)
    {
        t.Section("US-051 — Approuver / demander des changements / rejeter");

        // Scenario: Nominal - approbation finale mono-étape → Approved + PackageReadyForTransmission.
        {
            var ctx = new TestContext();
            var id = await RequestMonoStep(ctx);
            var view = await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = id, Verdict = ApprovalVerdict.Approve,
            });

            t.Check("SignOff → Approved (terminal)", view.StateCode == nameof(SignOffState.Approved));
            t.Check("Décision immuable enregistrée (moi/horodatage/v1)",
                view.Decisions.Count == 1 && view.Decisions[0] is { ApproverRole: "P02", TargetVersion: "v1" });
            t.Check("Horodatage serveur figé sur la décision", view.Decisions[0].DecidedAt == ctx.Clock.UtcNow);
            t.Check("Audit ApprovalGranted émis", ctx.Audit.Has(SignOffEventCodes.ApprovalGranted));
            t.Check("Notification ApprovalGranted émise", ctx.Notifications.Has(SignOffEventCodes.ApprovalGranted));
        }

        // Scenario: Multi-étapes - approbation d'une étape non finale → étape 2/2, pas de PackageReady.
        {
            var ctx = new TestContext();
            await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
            {
                Actor = TestContext.P07, ScopeKey = "FinalDocument", Preset = SignOffDepthPreset.DsgThenSgm,
            });
            var id = await RequestMonoStep(ctx, "FD-M", "v1", "M1"); // profondeur = 2 via config FinalDocument

            // Étape 1 requiert P03.
            var afterStep1 = await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P03, SignOffId = id, Verdict = ApprovalVerdict.Approve,
            });
            t.Check("Après étape 1 : reste InReview", afterStep1.StateCode == nameof(SignOffState.InReview));
            t.Check("Étape 2/2 ouverte", afterStep1 is { CurrentStep: 2, Depth: 2 });
            t.Check("Aucun ApprovalGranted final prématuré (1 seul granted)",
                ctx.Audit.Count(SignOffEventCodes.ApprovalGranted) == 1);

            // Étape 2 (finale) requiert P02.
            var afterStep2 = await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = id, Verdict = ApprovalVerdict.Approve,
            });
            t.Check("Après étape finale : Approved", afterStep2.StateCode == nameof(SignOffState.Approved));
            t.Check("Deux décisions tracées", afterStep2.Decisions.Count == 2);
        }

        // Scenario: Demande de changements → ChangesRequested (motif obligatoire).
        {
            var ctx = new TestContext();
            var id = await RequestMonoStep(ctx, "FD-C", "v1", "M1");
            var view = await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = id, Verdict = ApprovalVerdict.RequestChanges, Comment = "Revoir la section 2",
            });
            t.Check("SignOff → ChangesRequested", view.StateCode == nameof(SignOffState.ChangesRequested));
            t.Check("Audit ChangesRequested émis", ctx.Audit.Has(SignOffEventCodes.ChangesRequested));

            // Motif obligatoire : sans motif → refus (validation domaine).
            var id2 = await RequestMonoStep(ctx, "FD-C2", "v1", "M1");
            await t.Throws<SignOffValidationException>("Renvoi sans motif → refus", async () =>
                await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
                {
                    Actor = TestContext.P02, SignOffId = id2, Verdict = ApprovalVerdict.RequestChanges,
                }));
        }

        // Scenario: Rejet → Rejected.
        {
            var ctx = new TestContext();
            var id = await RequestMonoStep(ctx, "FD-R", "v1", "M1");
            var view = await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = id, Verdict = ApprovalVerdict.Reject, Comment = "Hors sujet",
            });
            t.Check("SignOff → Rejected", view.StateCode == nameof(SignOffState.Rejected));
            t.Check("Audit ApprovalRejected émis", ctx.Audit.Has(SignOffEventCodes.ApprovalRejected));
        }

        // Scenario: Permission refusée / Abuse - rôle non habilité au niveau k tente d'approuver.
        {
            var ctx = new TestContext();
            var id = await RequestMonoStep(ctx, "FD-P", "v1", "M1"); // étape unique requiert P02
            await t.Throws<SignOffAuthorizationException>("Rôle non habilité (P03) décide l'étape P02 → refus", async () =>
                await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
                {
                    Actor = TestContext.P03, SignOffId = id, Verdict = ApprovalVerdict.Approve,
                }));
            t.Check("Tentative refusée journalisée",
                ctx.Audit.Records.Any(r => r.Summary != null && r.Summary.Contains("refusée")));
        }

        // Scenario: garde anti-conflit - décider une version qui n'est plus la version soumise.
        {
            var ctx = new TestContext();
            var id = await RequestMonoStep(ctx, "FD-V", "v1", "M1");
            await t.Throws<SignOffValidationException>("Version attendue ≠ version figée → refus (conflit)", async () =>
                await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
                {
                    Actor = TestContext.P02, SignOffId = id, Verdict = ApprovalVerdict.Approve, ExpectedVersion = "v2",
                }));
        }
    }
}

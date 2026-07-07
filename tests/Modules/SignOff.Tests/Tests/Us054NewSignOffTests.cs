using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests.Tests;

/// <summary>US-054 — Nouveau Sign-off pour une nouvelle version (anti-report d'approbation, AB-04).</summary>
public static class Us054NewSignOffTests
{
    public static async Task Run(TestRunner t)
    {
        t.Section("US-054 — Nouvelle version ⇒ nouveau Sign-off");

        // Scenario: Nominal - nouveau sign-off après ChangesRequested.
        {
            var ctx = new TestContext();
            var v1 = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-1", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = v1.SignOffId, Verdict = ApprovalVerdict.RequestChanges, Comment = "Corriger",
            });

            // Nouvelle version v2 produite et soumise → nouveau SignOff distinct.
            var v2 = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-1", "v2", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            t.Check("Nouveau SignOff Requested sur v2", v2.StateCode == nameof(SignOffState.Requested) && v2.Version == "v2");
            t.Check("Identifiant distinct de celui de v1", v2.SignOffId != v1.SignOffId);

            var previous = await ctx.Module.Repository.GetAsync(v1.SignOffId);
            t.Check("Sign-off v1 reste invalidé (ChangesRequested) et non réutilisable",
                previous!.State == SignOffState.ChangesRequested);
        }

        // Scenario: Nominal - nouveau sign-off après Rejected.
        {
            var ctx = new TestContext();
            var v1 = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-2", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = v1.SignOffId, Verdict = ApprovalVerdict.Reject, Comment = "Non",
            });
            var v2 = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-2", "v2", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            t.Check("Après Rejected : nouveau SignOff distinct sur v2", v2.SignOffId != v1.SignOffId);
        }

        // Scenario: Abuse AB-04 - réutiliser un ancien sign-off Approved sur une version modifiée.
        {
            var ctx = new TestContext();
            // Approve v1.
            var v1 = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-3", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = v1.SignOffId, Verdict = ApprovalVerdict.Approve,
            });

            // La garde de transmission pour v2 est refusée : l'approbation de v1 ne vaut pas pour v2 (R-SGN-03).
            var check = await ctx.Module.TransmissionGuard.CheckAsync(TestContext.P03, TestContext.FinalDoc("FD-3", "v2"));
            t.Check("AB-04 : approbation v1 non reportée sur v2 (transmission bloquée)",
                check is { Allowed: false, ReasonCode: TransmissionCheck.VersionNotApproved });

            // Le sign-off v1 approuvé est terminal : impossible d'y ajouter une décision (pas de réutilisation).
            await t.Throws<SignOffStateException>("AB-04 : le Sign-off Approved v1 est terminal (aucune décision réutilisable)", async () =>
                await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
                {
                    Actor = TestContext.P02, SignOffId = v1.SignOffId, Verdict = ApprovalVerdict.Approve,
                }));

            // La reprise passe par un nouveau Sign-off sur v2 (exigé et créé).
            var v2 = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03, Target = TestContext.FinalDoc("FD-3", "v2", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });
            t.Check("AB-04 : nouveau Sign-off exigé et créé pour v2", v2.Version == "v2" && v2.SignOffId != v1.SignOffId);
        }

        // Scenario: Permission refusée - rôle non habilité relance le sign-off.
        {
            var ctx = new TestContext();
            await t.Throws<SignOffAuthorizationException>("Rôle non habilité relance le sign-off → refus", async () =>
                await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
                {
                    Actor = TestContext.P02, Target = TestContext.FinalDoc("FD-4", "v2", "M1"),
                    Confidentiality = SignOffConfidentiality.Confidential,
                }));
        }
    }
}

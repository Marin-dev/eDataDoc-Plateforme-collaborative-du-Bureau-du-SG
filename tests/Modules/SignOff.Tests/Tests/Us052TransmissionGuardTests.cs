using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests.Tests;

/// <summary>US-052 — Bloquer la transmission sans Sign-off approuvé (intégration BC-02).</summary>
public static class Us052TransmissionGuardTests
{
    /// <summary>Amène un FinalDoc jusqu'à Approved sur la version donnée (mono-étape).</summary>
    private static async Task ApproveMonoStep(TestContext ctx, string id, string version, string mission = "M1")
    {
        var view = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
        {
            Actor = TestContext.P03,
            Target = TestContext.FinalDoc(id, version, mission),
            Confidentiality = SignOffConfidentiality.Confidential,
        });
        await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
        {
            Actor = TestContext.P02, SignOffId = view.SignOffId, Verdict = ApprovalVerdict.Approve,
        });
    }

    public static async Task Run(TestRunner t)
    {
        t.Section("US-052 — Bloquer la transmission sans Sign-off approuvé");

        // Scenario: Nominal - transmission autorisée sur version approuvée.
        {
            var ctx = new TestContext();
            await ApproveMonoStep(ctx, "FD-1", "v1");
            var check = await ctx.Module.TransmissionGuard.CheckAsync(TestContext.P03, TestContext.FinalDoc("FD-1", "v1"));
            t.Check("v1 approuvée → transmission autorisée", check.Allowed);
        }

        // Scenario: Bloqué - version courante (v2) différente de la version approuvée (v1).
        {
            var ctx = new TestContext();
            await ApproveMonoStep(ctx, "FD-1", "v1");
            var check = await ctx.Module.TransmissionGuard.CheckAsync(TestContext.P03, TestContext.FinalDoc("FD-1", "v2"));
            t.Check("v2 non approuvée → bloquée", !check.Allowed);
            t.Check("Motif VersionNotApproved (R-SGN-01)", check.ReasonCode == TransmissionCheck.VersionNotApproved);
        }

        // Scenario: Bloqué - aucun sign-off approuvé (R-MIS-02).
        {
            var ctx = new TestContext();
            var check = await ctx.Module.TransmissionGuard.CheckAsync(TestContext.P03, TestContext.FinalDoc("FD-none", "v1"));
            t.Check("Aucun sign-off approuvé → bloquée", !check.Allowed);
            t.Check("Motif NoApprovedSignOff", check.ReasonCode == TransmissionCheck.NoApprovedSignOff);
        }

        // Scenario: Permission refusée - acteur non habilité à transmettre → NotAuthorized + journalisation.
        {
            var ctx = new TestContext();
            await ApproveMonoStep(ctx, "FD-1", "v1");
            var check = await ctx.Module.TransmissionGuard.CheckAsync(TestContext.P02, TestContext.FinalDoc("FD-1", "v1"));
            t.Check("Acteur non habilité (P02) → bloqué NotAuthorized", check is { Allowed: false, ReasonCode: TransmissionCheck.NotAuthorized });
            t.Check("Tentative journalisée", ctx.Audit.Records.Any(r => r.Summary != null && r.Summary.Contains("bloquée")));
        }

        // Scenario: Abuse AB-03 - transmission d'un package sans sign-off approuvé → bloquée.
        {
            var ctx = new TestContext();
            var check = await ctx.Module.TransmissionGuard.CheckAsync(TestContext.P03, TestContext.Package("PKG-9", "v1"));
            t.Check("AB-03 : package sans sign-off approuvé → bloqué (SEC-REQ-16)", !check.Allowed);
        }
    }
}

using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests.Tests;

/// <summary>
/// US-055 — Inbox « Mes approbations » : lister les sign-offs en attente de la décision du profil courant.
/// Couvre les critères d'acceptation SERVEUR (liste calculée serveur, multi-étapes, non-approbateur → vide,
/// cloisonnement mission → exclusion). Réutilise la garde testée <c>RoleBasedSignOffAuthorization.CanDecide</c>.
/// </summary>
public static class Us055PendingApprovalsTests
{
    private static async Task RequestMonoStep(TestContext ctx, string id, string version = "v1", string mission = "M1")
    {
        await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
        {
            Actor = TestContext.P03,
            Target = TestContext.FinalDoc(id, version, mission),
            Confidentiality = SignOffConfidentiality.Confidential,
        });
    }

    public static async Task Run(TestRunner t)
    {
        t.Section("US-055 — Inbox « Mes approbations » (sign-offs en attente de MA décision)");

        // Scenario: [serveur] Liste des sign-offs en attente de la décision de P02 (deux versions InReview).
        {
            var ctx = new TestContext();
            await RequestMonoStep(ctx, "FD-A");
            await RequestMonoStep(ctx, "FD-B");

            var pending = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P02);
            t.Check("P02 voit ses deux sign-offs en attente", pending.Count == 2);
            t.Check("Chaque item porte l'identité de routage vers le SignOffPanel",
                pending.All(p => !string.IsNullOrWhiteSpace(p.SignOffId)
                                 && !string.IsNullOrWhiteSpace(p.MissionId)
                                 && !string.IsNullOrWhiteSpace(p.TargetId)));
            t.Check("Progression « Étape k/n » exposée (mono-étape : 1/1)",
                pending.All(p => p is { CurrentStep: 1, Depth: 1 }));
        }

        // Scenario: [serveur] Multi-étapes — une version à l'étape d'un AUTRE approbateur n'apparaît pas.
        {
            var ctx = new TestContext();
            // Config à 2 étapes (P03 puis P02) pour la portée FinalDocument.
            await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
            {
                Actor = TestContext.P07, ScopeKey = "FinalDocument", Preset = SignOffDepthPreset.DsgThenSgm,
            });
            await RequestMonoStep(ctx, "FD-MS"); // profondeur 2 : étape courante = 1 (P03)

            // À l'étape 1 (P03), le sign-off attend P03 — PAS P02.
            var pendingP02Step1 = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P02);
            t.Check("Étape 1/2 (P03) — n'apparaît PAS comme actionnable pour P02", pendingP02Step1.Count == 0);
            var pendingP03Step1 = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P03);
            t.Check("Étape 1/2 (P03) — apparaît pour P03", pendingP03Step1.Count == 1 && pendingP03Step1[0].CurrentStep == 1);

            // P03 approuve l'étape 1 → l'étape 2 (P02) s'ouvre.
            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P03, SignOffId = pendingP03Step1[0].SignOffId, Verdict = ApprovalVerdict.Approve,
            });
            var pendingP02Step2 = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P02);
            t.Check("Étape 2/2 ouverte — apparaît maintenant pour P02", pendingP02Step2.Count == 1 && pendingP02Step2[0].CurrentStep == 2);
            var pendingP03Step2 = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P03);
            t.Check("Étape 2/2 — n'apparaît plus pour P03 (étape d'un autre approbateur)", pendingP03Step2.Count == 0);
        }

        // Scenario: [serveur] Rôle non-approbateur — liste vide SANS fuite (jamais un refus révélateur).
        {
            var ctx = new TestContext();
            await RequestMonoStep(ctx, "FD-N1");
            await RequestMonoStep(ctx, "FD-N2");

            var pendingP03 = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P03); // non approbateur de l'étape (P02)
            t.Check("P03 (non approbateur mono-étape) → liste vide", pendingP03.Count == 0);
            var pendingP07 = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P07); // Admin, jamais approbateur
            t.Check("P07 (Admin non approbateur) → liste vide", pendingP07.Count == 0);
        }

        // Scenario: [serveur] Cloisonnement mission — une version hors périmètre est EXCLUE (non-divulgation).
        //  Les deux sign-offs sont créés avec toutes les missions habilitées, puis la mission M-SECRET est
        //  retirée de la portée de LECTURE : la garde CanDecide (habilitation mission) l'exclut de l'inbox.
        {
            var ctx = new TestContext();
            await RequestMonoStep(ctx, "FD-OK", "v1", "M1");
            await RequestMonoStep(ctx, "FD-HS", "v1", "M-SECRET");

            ctx.MissionHabilitation.DeniedMissions.Add("M-SECRET"); // hors portée de l'approbateur à la lecture
            var pending = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P02);
            t.Check("P02 ne voit que la mission de sa portée (M-SECRET exclue, non-divulgation)",
                pending.Count == 1 && pending[0].MissionId == "M1");
        }

        // Scenario: [serveur] Sign-off clôturé (Approved/ChangesRequested) — n'est plus « en attente ».
        {
            var ctx = new TestContext();
            await RequestMonoStep(ctx, "FD-CL");
            var before = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P02);
            t.Check("Avant décision : présent", before.Count == 1);

            await ctx.Module.RecordDecision.DecideAsync(new RecordDecisionCommand
            {
                Actor = TestContext.P02, SignOffId = before[0].SignOffId, Verdict = ApprovalVerdict.Approve,
            });
            var after = await ctx.Module.PendingApprovals.ForApproverAsync(TestContext.P02);
            t.Check("Après approbation finale (Approved, clôturé) : disparaît de l'attente", after.Count == 0);
        }
    }
}

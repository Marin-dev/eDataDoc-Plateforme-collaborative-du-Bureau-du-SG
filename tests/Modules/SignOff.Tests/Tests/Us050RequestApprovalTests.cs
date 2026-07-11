using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests.Tests;

/// <summary>US-050 — Demander l'approbation d'une version (création SignOff Requested + trace).</summary>
public static class Us050RequestApprovalTests
{
    public static async Task Run(TestRunner t)
    {
        t.Section("US-050 — Demander l'approbation d'une version");

        // Scenario: Nominal - demande d'approbation mono-étape.
        {
            var ctx = new TestContext();
            var view = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03,
                Target = TestContext.FinalDoc("FD-1", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.Confidential,
            });

            t.Check("SignOff créé au statut Requested", view.StateCode == nameof(SignOffState.Requested));
            t.Check("Cible = FinalDocId@v1", view is { TargetId: "FD-1", Version: "v1" });
            t.Check("Étape 1/1 (défaut mono-étape)", view is { CurrentStep: 1, Depth: 1 });
            t.Check("Demande tracée en audit (ApprovalRequested)", ctx.Audit.Has(SignOffEventCodes.ApprovalRequested));
            t.Check("Trace liée à la version exacte v1",
                ctx.Audit.Last(SignOffEventCodes.ApprovalRequested)?.Target.Version == "v1");
            t.Check("Horodatage serveur figé sur la trace",
                ctx.Audit.Last(SignOffEventCodes.ApprovalRequested)?.OccurredAt == ctx.Clock.UtcNow);
        }

        // Scenario: Nominal - Mission Package multi-étapes configuré (n=2).
        {
            var ctx = new TestContext();
            await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
            {
                Actor = TestContext.P07,
                ScopeKey = "Package",
                Preset = SignOffDepthPreset.DsgThenSgm,
            });

            var view = await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
            {
                Actor = TestContext.P03,
                Target = TestContext.Package("PKG-1", "v1", "M1"),
                Confidentiality = SignOffConfidentiality.HighlyConfidential,
                ScopeKey = "Package",
            });

            t.Check("Mission Package : SignOff Requested créé", view.StateCode == nameof(SignOffState.Requested));
            t.Check("Étape 1/2 affichée (preset DSG→SGM)", view is { CurrentStep: 1, Depth: 2 });
        }

        // Scenario: Etat Erreur - échec (version inexistante/non figeable) → aucune version figée.
        {
            var ctx = new TestContext();
            ctx.VersionChecker.Result = false; // cible non figeable
            await t.Throws<SignOffValidationException>("Version non figeable → refus, aucun SignOff", async () =>
                await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
                {
                    Actor = TestContext.P03,
                    Target = TestContext.FinalDoc("FD-X", "v9", "M1"),
                    Confidentiality = SignOffConfidentiality.Confidential,
                }));

            var found = await ctx.Module.Repository.FindByTargetAsync(SignOffTargetKind.FinalDocument, "FD-X");
            t.Check("Aucun SignOff créé sur cible invalide", found.Count == 0);
        }

        // Scenario: Permission refusée - demande sur mission non habilitée (M9) → refus + journalisation.
        {
            var ctx = new TestContext();
            ctx.MissionHabilitation.DeniedMissions.Add("M9");
            await t.Throws<SignOffAuthorizationException>("Demande sur mission non habilitée → refus", async () =>
                await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
                {
                    Actor = TestContext.P03,
                    Target = TestContext.FinalDoc("FD-9", "v1", "M9"),
                    Confidentiality = SignOffConfidentiality.Confidential,
                }));
            t.Check("Refus journalisé", ctx.Audit.Records.Any(r => r.Summary != null && r.Summary.Contains("refusée")));
        }

        // Scenario: Permission refusée - rôle non habilité (P02 n'est pas demandeur) → refus.
        {
            var ctx = new TestContext();
            await t.Throws<SignOffAuthorizationException>("Rôle non demandeur (P02) → refus", async () =>
                await ctx.Module.RequestApproval.RequestAsync(new RequestApprovalCommand
                {
                    Actor = TestContext.P02,
                    Target = TestContext.FinalDoc("FD-2", "v1", "M1"),
                    Confidentiality = SignOffConfidentiality.Confidential,
                }));
        }
    }
}

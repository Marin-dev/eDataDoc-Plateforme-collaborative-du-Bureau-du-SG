using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests.Tests;

/// <summary>US-092 — Configurer la profondeur du workflow de sign-off (Admin, invariant >= 1).</summary>
public static class Us092DepthConfigTests
{
    public static async Task Run(TestRunner t)
    {
        t.Section("US-092 — Configurer la profondeur du Sign-off");

        // Scenario: Configuration mono-étape par défaut (portée non réglée).
        {
            var ctx = new TestContext();
            var effective = await ctx.Module.Configuration.GetEffectiveAsync("Speech");
            t.Check("Défaut mono-étape (profondeur 1)", effective.Depth == 1);
            t.Check("Étape par défaut = P02 (SGM)", effective.Steps[0].RequiredApproverRole == "P02");
        }

        // Scenario: Configuration multi-étapes avec preset DSG → SGM (journalisée avant/après).
        {
            var ctx = new TestContext();
            var result = await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
            {
                Actor = TestContext.P07, ScopeKey = "Mission:HighLevel", Preset = SignOffDepthPreset.DsgThenSgm,
            });
            t.Check("Profondeur enregistrée = 2", result.NewDepth == 2);
            t.Check("Ordre P03 puis P02", result.Steps.SequenceEqual(new[] { "P03", "P02" }));
            t.Check("Journalisé avant/après (1 -> 2)", result.PreviousDepth == 1 && result.NewDepth == 2);

            var effective = await ctx.Module.Configuration.GetEffectiveAsync("Mission:HighLevel");
            t.Check("Config effective reflète 2 étapes", effective.Depth == 2);
        }

        // Scenario: Interdiction de 0 étape (invariant) — config précédente (>= 1) reste en vigueur.
        {
            var ctx = new TestContext();
            await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
            {
                Actor = TestContext.P07, ScopeKey = "Speech", Preset = SignOffDepthPreset.DsgThenSgm,
            });
            await t.Throws<SignOffValidationException>("Profondeur 0 → refus", async () =>
                await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
                {
                    Actor = TestContext.P07, ScopeKey = "Speech", ApproverRolesInOrder = Array.Empty<string>(),
                }));
            var effective = await ctx.Module.Configuration.GetEffectiveAsync("Speech");
            t.Check("Config précédente (>= 1) conservée après refus", effective.Depth == 2);
        }

        // Scenario: Non-admin refusé (abuse) → refus + journalisation.
        {
            var ctx = new TestContext();
            await t.Throws<SignOffAuthorizationException>("Non-admin (P03) configure → refus", async () =>
                await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
                {
                    Actor = TestContext.P03, ScopeKey = "Speech", Preset = SignOffDepthPreset.SingleStepSgm,
                }));
            t.Check("Tentative de configuration refusée journalisée",
                ctx.Audit.Records.Any(r => r.Summary != null && r.Summary.Contains("refusée")));
        }

        // Scenario: Profondeur max respectée (garde-fou simplicité).
        {
            var ctx = new TestContext();
            await t.Throws<SignOffValidationException>("Profondeur > max → refus", async () =>
                await ctx.Module.Configuration.ConfigureAsync(new ConfigureDepthCommand
                {
                    Actor = TestContext.P07, ScopeKey = "Speech",
                    ApproverRolesInOrder = new[] { "P03", "P03", "P03", "P02", "P02", "P02" },
                }));
        }

        // Scenario: Etat Erreur avec retry - service de configuration indisponible.
        {
            var failingStore = new ThrowingConfigurationStore();
            var service = new ConfigureSignOffDepthService(
                failingStore, new RoleBasedSignOffAuthorization(), new RecordingAuditSink(), new FakeServerClock());
            await t.Throws<InvalidOperationException>("Service indisponible → erreur (UI: retry)", async () =>
                await service.GetEffectiveAsync("Speech"));
        }
    }

    /// <summary>Store simulant l'indisponibilité (US-092 : état Erreur avec réessai côté UI).</summary>
    private sealed class ThrowingConfigurationStore : ISignOffConfigurationStore
    {
        public Task<SignOffDepthConfiguration?> GetAsync(string scopeKey, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Service de configuration indisponible.");

        public Task SaveAsync(SignOffDepthConfiguration configuration, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Service de configuration indisponible.");
    }
}

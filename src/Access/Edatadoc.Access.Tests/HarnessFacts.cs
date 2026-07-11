using Edatadoc.Access.Tests.Tests;
using Xunit;

namespace Edatadoc.Access.Tests;

// Pont xUnit de la lane BC-08 Access (socle EPIC-00) — convergence outillage DEC-0060/DEC-0069.
// Chaque [Fact] rejoue un groupe de scénarios de l'ancien Program.cs (même ordre, logique inchangée).
public sealed class HarnessFacts
{
    private static void RunScenarioGroup(System.Action<TestRunner> group)
    {
        var runner = new TestRunner();
        group(runner);
        Assert.True(runner.FailedCount == 0,
            $"{runner.FailedCount} scénario(s) en échec sur {runner.PassedCount + runner.FailedCount} (voir la sortie console).");
    }

    [Fact] public void Us001Login() => RunScenarioGroup(Us001LoginTests.Run);
    [Fact] public void Us003Guard() => RunScenarioGroup(Us003GuardTests.Run);
    [Fact] public void Us008RouteAccess() => RunScenarioGroup(Us008RouteAccessTests.Run);
    [Fact] public void Us038Cloisonnement() => RunScenarioGroup(Us038CloisonnementTests.Run);
    [Fact] public void Us090AdminProfiles() => RunScenarioGroup(Us090AdminProfilesTests.Run);
    [Fact] public void Us091Confidentiality() => RunScenarioGroup(Us091ConfidentialityTests.Run);
    [Fact] public void Us093ProdGuard() => RunScenarioGroup(Us093ProdGuardTests.Run);
    [Fact] public void Us046LinkValidator() => RunScenarioGroup(Us046LinkValidatorTests.Run);
}

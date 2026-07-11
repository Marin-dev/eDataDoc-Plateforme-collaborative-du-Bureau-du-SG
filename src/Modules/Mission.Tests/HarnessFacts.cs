using EDataDoc.Modules.Mission.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.Mission.Tests;

/// <summary>
/// Pont xUnit du harnais de test BCL de la lane BC-02 (Mission Orchestration).
/// Chaque [Fact] rejoue un groupe de scénarios de l'ancien Program.cs via un TestRunner
/// et échoue si un seul scénario est rouge. La logique des scénarios reste inchangée :
/// convergence outillage DEC-0060 / DEC-0069, xUnit approuvé DEC-0034 / DEC-0037.
/// </summary>
public sealed class HarnessFacts
{
    private static void RunScenarioGroup(System.Action<TestRunner> group)
    {
        var runner = new TestRunner();
        group(runner);
        Assert.True(runner.FailedCount == 0,
            $"{runner.FailedCount} scénario(s) en échec sur {runner.PassedCount + runner.FailedCount} (voir la sortie console).");
    }

    [Fact] public void Us020_Provisioning() => RunScenarioGroup(Us020ProvisioningTests.Run);
    [Fact] public void Us021_Lifecycle() => RunScenarioGroup(Us021LifecycleTests.Run);
    [Fact] public void Us022_Logistics() => RunScenarioGroup(Us022LogisticsTests.Run);
    [Fact] public void Us060_Consultation() => RunScenarioGroup(Us060ConsultationTests.Run);
    [Fact] public void Us062_Degraded() => RunScenarioGroup(Us062DegradedTests.Run);
}

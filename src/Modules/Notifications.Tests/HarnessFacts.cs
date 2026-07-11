using EDataDoc.Modules.Notifications.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.Notifications.Tests;

/// <summary>
/// Pont xUnit du harnais BC-09 Notifications (convergence outillage DEC-0060/DEC-0069).
/// Chaque groupe de scénarios console (classe XxxTests.Run) est exposé comme un [Fact].
/// La logique des scénarios est INCHANGÉE : ce pont ne fait qu'exécuter chaque groupe et
/// échouer le test si au moins un scénario console est en échec.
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

    [Fact] public void NotificationDomain() => RunScenarioGroup(NotificationDomainTests.Run);
    [Fact] public void Us005NotificationCenter() => RunScenarioGroup(Us005NotificationCenterTests.Run);
    [Fact] public void Us037NotifyRequests() => RunScenarioGroup(Us037NotifyRequestsTests.Run);
}

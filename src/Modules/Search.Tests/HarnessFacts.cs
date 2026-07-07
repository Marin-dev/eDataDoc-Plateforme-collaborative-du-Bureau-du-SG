using EDataDoc.Modules.Search.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.Search.Tests;

/// <summary>
/// Pont xUnit du harnais de test BC-07 Search & Discovery (lane BC-Search).
/// Convergence outillage DEC-0060/DEC-0069 : les scénarios BCL existants sont exposés à dotnet test / CI TRX
/// SANS modification de leur logique. Chaque [Fact] exécute un groupe de scénarios et échoue si l'un d'eux échoue.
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

    [Fact] public void SearchDomain() => RunScenarioGroup(SearchDomainTests.Run);
    [Fact] public void Us080_Search() => RunScenarioGroup(Us080SearchTests.Run);
}

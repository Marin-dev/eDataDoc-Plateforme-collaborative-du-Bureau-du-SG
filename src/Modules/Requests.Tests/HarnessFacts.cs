using EDataDoc.Modules.Requests.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.Requests.Tests;

/// <summary>
/// Pont xUnit de la lane BC-03 (Input Request &amp; Contribution). Chaque [Fact] exécute un
/// groupe de scénarios du harnais console existant (logique inchangée) et échoue si au moins
/// un scénario est rouge. Convergence outillage DEC-0060 / DEC-0069 (xUnit approuvé DEC-0034/0037).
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

    [Fact] public void Us030_Create() => RunScenarioGroup(Us030CreateTests.Run);
    [Fact] public void Us031_RequestCentre() => RunScenarioGroup(Us031RequestCentreTests.Run);
    [Fact] public void Us032_Submit() => RunScenarioGroup(Us032SubmitTests.Run);
    [Fact] public void Us032_SaveDraft() => RunScenarioGroup(Us032SaveDraftTests.Run);
    [Fact] public void Us033_NoInputs() => RunScenarioGroup(Us033NoInputsTests.Run);
    [Fact] public void Us034_Return() => RunScenarioGroup(Us034ReturnTests.Run);
    [Fact] public void Us039_ReviewGate() => RunScenarioGroup(Us039ReviewGateTests.Run);
    [Fact] public void Us094_Preview() => RunScenarioGroup(Us094PreviewTests.Run);
    [Fact] public void Us035_Cancel() => RunScenarioGroup(Us035CancelTests.Run);
    [Fact] public void Us036_Tracking() => RunScenarioGroup(Us036TrackingTests.Run);
    [Fact] public void Us037_DeadlineScan() => RunScenarioGroup(Us037DeadlineScanTests.Run);
    [Fact] public void Us002_Dashboard() => RunScenarioGroup(Us002DashboardTests.Run);
    [Fact] public void Us046_SourceFileLink() => RunScenarioGroup(Us046SourceFileLinkTests.Run);
    [Fact] public void Adr039_ContentStore() => RunScenarioGroup(Adr039ContentStoreTests.Run);
}

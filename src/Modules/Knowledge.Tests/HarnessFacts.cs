using EDataDoc.Modules.Knowledge.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.Knowledge.Tests;

/// <summary>
/// Pont xUnit de la lane BC-Knowledge. Les scénarios sont conservés tels quels dans les classes
/// UsNNN...Tests (harnais BCL d'origine) ; ce pont les rend découvrables par `dotnet test` et
/// produit un TRX exploitable en CI (convergence xUnit — DEC-0060/DEC-0069). Un TestRunner neuf
/// par test garantit l'isolation ; le détail des échecs est imprimé sur la console (capturée par xUnit).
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

    // Un [Fact] par appel XxxTests.Run de l'ancien Program.cs, dans le même ordre :
    [Fact] public void Us070_DecisionCapture() => RunScenarioGroup(Us070DecisionCaptureTests.Run);
    [Fact] public void Us071_EnrichReport() => RunScenarioGroup(Us071EnrichReportTests.Run);
    [Fact] public void Us072_PublishReport() => RunScenarioGroup(Us072PublishReportTests.Run);
    [Fact] public void Us073_Archive() => RunScenarioGroup(Us073ArchiveTests.Run);
    [Fact] public void Us081_KnowledgeCentre() => RunScenarioGroup(Us081KnowledgeCentreTests.Run);
    [Fact] public void Us082_Reuse() => RunScenarioGroup(Us082ReuseTests.Run);
    [Fact] public void O4_DataDocWall() => RunScenarioGroup(O4DataDocWallTests.Run);
    [Fact] public void O4_Directory() => RunScenarioGroup(O4DirectoryTests.Run);
}

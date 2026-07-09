using EDataDoc.Modules.Documents.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.Documents.Tests;

/// <summary>
/// Pont xUnit de la lane BC-04 (US-040..044, US-061). Les scénarios sont conservés tels quels dans
/// les classes <c>UsNNN...Tests</c> (harnais BCL d'origine) ; ce pont les rend découvrables par
/// <c>dotnet test</c> et produit un TRX exploitable en CI (convergence xUnit — DEC-0060/DEC-0069).
/// Un <see cref="TestRunner"/> neuf par test garantit l'isolation ; le détail des échecs est
/// imprimé sur la console (capturée par xUnit).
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

    [Fact] public void US040_Consolidation() => RunScenarioGroup(Us040ConsolidationTests.Run);
    [Fact] public void US041_Assembly() => RunScenarioGroup(Us041AssemblyTests.Run);
    [Fact] public void US042_Upload() => RunScenarioGroup(Us042UploadTests.Run);
    [Fact] public void US043_SourceOfTruth() => RunScenarioGroup(Us043SourceOfTruthTests.Run);
    [Fact] public void US044_Freeze() => RunScenarioGroup(Us044FreezeTests.Run);
    [Fact] public void US061_VersionAuthority() => RunScenarioGroup(Us061VersionAuthorityTests.Run);
    [Fact] public void US046_SourceFileLink() => RunScenarioGroup(Us046SourceFileLinkTests.Run);
    [Fact] public void US045_StructuredPreview() => RunScenarioGroup(Us045StructuredPreviewTests.Run);
    [Fact] public void Adr039_AssembledContent() => RunScenarioGroup(Adr039AssembledContentTests.Run);
}

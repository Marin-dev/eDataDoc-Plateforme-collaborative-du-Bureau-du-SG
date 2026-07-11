using EDataDoc.Modules.Planning.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.Planning.Tests;

/// <summary>
/// Pont xUnit de la lane BC-01 (US-010..013, US-023). Les scénarios sont conservés tels quels dans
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

    [Fact] public void US011_Register() => RunScenarioGroup(Us011RegisterTests.Run);
    [Fact] public void US012_Decision() => RunScenarioGroup(Us012DecisionTests.Run);
    [Fact] public void US010_Calendar() => RunScenarioGroup(Us010CalendarTests.Run);
    [Fact] public void US013_Cloisonnement() => RunScenarioGroup(Us013CloisonnementTests.Run);
    [Fact] public void US023_Meetings() => RunScenarioGroup(Us023MeetingsTests.Run);
    [Fact] public void TMTG01_MissionMeetings() => RunScenarioGroup(TMtg01MissionMeetingsTests.Run);
    [Fact] public void US095_Participation() => RunScenarioGroup(Us095ParticipationTests.Run);
}

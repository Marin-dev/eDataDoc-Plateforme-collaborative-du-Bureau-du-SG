using EDataDoc.Modules.SignOff.Tests.Tests;
using Xunit;

namespace EDataDoc.Modules.SignOff.Tests;

/// <summary>
/// Pont xUnit du harnais BC-05 Approval &amp; Sign-off (convergence outillage DEC-0060 / DEC-0069).
/// Chaque groupe de scénarios de l'ancien Program.cs devient un [Fact] : la logique des scénarios
/// (classes UsNNN...Tests.Run) est inchangée ; seul le mode d'exécution passe de console à xUnit.
/// Un [Fact] échoue si au moins un scénario du groupe est en échec (FailedCount &gt; 0).
/// </summary>
public sealed class HarnessFacts
{
    private static async Task RunScenarioGroupAsync(System.Func<TestRunner, Task> group)
    {
        var runner = new TestRunner();
        await group(runner);
        Assert.True(runner.FailedCount == 0,
            $"{runner.FailedCount} scénario(s) en échec sur {runner.PassedCount + runner.FailedCount} (voir la sortie console).");
    }

    [Fact] public Task Us050_RequestApproval() => RunScenarioGroupAsync(Us050RequestApprovalTests.Run);
    [Fact] public Task Us051_Decision() => RunScenarioGroupAsync(Us051DecisionTests.Run);
    [Fact] public Task Us052_TransmissionGuard() => RunScenarioGroupAsync(Us052TransmissionGuardTests.Run);
    [Fact] public Task Us053_AuditTrace() => RunScenarioGroupAsync(Us053AuditTraceTests.Run);
    [Fact] public Task Us054_NewSignOff() => RunScenarioGroupAsync(Us054NewSignOffTests.Run);
    [Fact] public Task Us055_PendingApprovals() => RunScenarioGroupAsync(Us055PendingApprovalsTests.Run);
    [Fact] public Task Us092_DepthConfig() => RunScenarioGroupAsync(Us092DepthConfigTests.Run);
}

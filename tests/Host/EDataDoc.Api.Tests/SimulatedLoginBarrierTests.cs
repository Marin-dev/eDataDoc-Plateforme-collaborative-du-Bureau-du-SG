using Edatadoc.Access.Application;
using Edatadoc.Access.Infrastructure;
using Xunit;
using Microsoft.Extensions.DependencyInjection;

namespace EDataDoc.Api.Tests;

/// <summary>
/// Prouve la BARRIÈRE A-SIM (ADR-012 §4, défense en profondeur AU-DESSUS de <c>SimulatedModeGuard</c>) :
/// le host n'enregistre PAS le chemin de login simulé quand l'environnement résout Production.
/// </summary>
public sealed class SimulatedLoginBarrierTests
{
    private static ServiceProvider BuildAccess(bool registerSimulatedLogin)
    {
        var services = new ServiceCollection();
        // Ports transverses requis par BC-08, fournis par le host.
        services.AddSingleton<IAccessAuditSink>(new NoopAuditSink());
        services.AddSingleton<ISystemEnvironment>(new FixedEnvironment(
            registerSimulatedLogin ? EnvironmentKind.NonProduction : EnvironmentKind.Production));
        services.AddAccessModule(registerSimulatedLogin);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void NonProduction_registers_simulated_login()
    {
        using var sp = BuildAccess(registerSimulatedLogin: true);
        Assert.NotNull(sp.GetService<SimulatedLoginService>());
    }

    [Fact]
    public void Production_does_not_register_simulated_login()
    {
        using var sp = BuildAccess(registerSimulatedLogin: false);
        // A-SIM : le chemin de login simulé est ABSENT du conteneur en Production.
        Assert.Null(sp.GetService<SimulatedLoginService>());
        // Le reste du contrat BC-08 (garde d'accès réelle) reste disponible.
        Assert.NotNull(sp.GetService<AccessGuard>());
        Assert.NotNull(sp.GetService<SimulatedModeGuard>());
    }

    private sealed class NoopAuditSink : IAccessAuditSink
    {
        public void Record(AccessAuditEntry entry) { }
    }

    private sealed class FixedEnvironment : ISystemEnvironment
    {
        private readonly EnvironmentKind _kind;
        public FixedEnvironment(EnvironmentKind kind) => _kind = kind;
        public EnvironmentKind Resolve() => _kind;
    }
}

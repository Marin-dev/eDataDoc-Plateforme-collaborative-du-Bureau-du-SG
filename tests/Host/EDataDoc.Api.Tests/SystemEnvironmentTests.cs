using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;
using Xunit;

namespace EDataDoc.Api.Tests;

/// <summary>
/// Prouve la résolution FAIL-CLOSED de l'environnement (ADR-012 §4, SEC-REQ-02). La barrière A-SIM et le
/// <c>SimulatedModeGuard</c> reposent sur ce signal : en cas de doute, jamais NonProduction.
/// </summary>
public sealed class SystemEnvironmentTests
{
    [Theory]
    [InlineData("Production", null, EnvironmentKind.Production)]
    [InlineData("production", null, EnvironmentKind.Production)]
    [InlineData("NonProduction", null, EnvironmentKind.NonProduction)]
    [InlineData("nonproduction", null, EnvironmentKind.NonProduction)]
    public void Explicit_value_is_authoritative(string explicitValue, string? host, EnvironmentKind expected) =>
        Assert.Equal(expected, HostSystemEnvironment.Resolve(explicitValue, host));

    [Theory]
    [InlineData("prod")]        // ambiguïté : ni "Production" ni "NonProduction"
    [InlineData("Preprod")]
    [InlineData("staging?")]
    [InlineData("  ")]          // considéré vide -> retombe sur l'hôte (ici null -> Unknown, cf. test suivant)
    public void Ambiguous_explicit_value_fails_closed_to_unknown(string ambiguous)
    {
        // Une valeur explicite NON reconnue doit résoudre Unknown (fail-closed), jamais NonProduction.
        var result = HostSystemEnvironment.Resolve(ambiguous, hostEnvironmentName: "Production");
        if (string.IsNullOrWhiteSpace(ambiguous))
            Assert.Equal(EnvironmentKind.Production, result); // vide -> fallback hôte (Production)
        else
            Assert.Equal(EnvironmentKind.Unknown, result);
    }

    [Fact]
    public void No_explicit_and_no_host_fails_closed_to_unknown() =>
        Assert.Equal(EnvironmentKind.Unknown, HostSystemEnvironment.Resolve(explicitValue: null, hostEnvironmentName: null));

    [Theory]
    [InlineData("Development", EnvironmentKind.NonProduction)]
    [InlineData("Staging", EnvironmentKind.NonProduction)]
    [InlineData("Production", EnvironmentKind.Production)]
    public void Host_environment_fallback_maps_production_only_to_production(string hostName, EnvironmentKind expected) =>
        Assert.Equal(expected, HostSystemEnvironment.Resolve(explicitValue: null, hostEnvironmentName: hostName));
}

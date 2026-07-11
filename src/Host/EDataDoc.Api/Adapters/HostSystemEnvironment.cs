using Edatadoc.Access.Application;
using EDataDoc.Api.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// Adaptateur RÉEL du port <see cref="ISystemEnvironment"/> (ADR-012 §2/§4). Résout l'environnement à
/// partir de deux sources de confiance SERVEUR :
/// <list type="number">
///   <item>la clé de configuration explicite <c>Edatadoc:Environment</c> (=<c>EDATADOC_ENVIRONMENT</c>) ;</item>
///   <item>à défaut, <see cref="IHostEnvironment"/> (Production ⇒ Production ; tout le reste ⇒ NonProduction).</item>
/// </list>
///
/// FAIL-CLOSED (SEC-REQ-02) : si la clé explicite est présente mais AMBIGUË (valeur non reconnue), on
/// résout <see cref="EnvironmentKind.Unknown"/> — jamais NonProduction par défaut optimiste. C'est ce
/// signal que <c>SimulatedModeGuard</c> transforme en refus du mode simulé, et que la barrière A-SIM du
/// host utilise pour ne PAS enregistrer le chemin de login simulé.
/// </summary>
public sealed class HostSystemEnvironment : ISystemEnvironment
{
    private readonly IHostEnvironment _hostEnvironment;
    private readonly EnvironmentOptions _options;

    public HostSystemEnvironment(IHostEnvironment hostEnvironment, IOptions<EnvironmentOptions> options)
    {
        _hostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public EnvironmentKind Resolve() => Resolve(_options.Environment, _hostEnvironment.EnvironmentName);

    /// <summary>
    /// Résolution pure (testable sans hôte). Priorité à la clé explicite ; fail-closed si ambiguë.
    /// </summary>
    public static EnvironmentKind Resolve(string? explicitValue, string? hostEnvironmentName)
    {
        if (!string.IsNullOrWhiteSpace(explicitValue))
        {
            var value = explicitValue.Trim();
            if (string.Equals(value, "Production", StringComparison.OrdinalIgnoreCase))
                return EnvironmentKind.Production;
            if (string.Equals(value, "NonProduction", StringComparison.OrdinalIgnoreCase))
                return EnvironmentKind.NonProduction;

            // Clé explicite présente mais non reconnue ⇒ ambiguïté ⇒ fail-closed.
            return EnvironmentKind.Unknown;
        }

        // Pas de clé explicite : on retombe sur l'hôte ASP.NET Core.
        if (!string.IsNullOrWhiteSpace(hostEnvironmentName)
            && string.Equals(hostEnvironmentName, "Production", StringComparison.OrdinalIgnoreCase))
            return EnvironmentKind.Production;

        // Environnements ASP.NET Core connus non-production (Development, Staging, tests...).
        if (!string.IsNullOrWhiteSpace(hostEnvironmentName))
            return EnvironmentKind.NonProduction;

        // Aucune information fiable ⇒ fail-closed.
        return EnvironmentKind.Unknown;
    }
}

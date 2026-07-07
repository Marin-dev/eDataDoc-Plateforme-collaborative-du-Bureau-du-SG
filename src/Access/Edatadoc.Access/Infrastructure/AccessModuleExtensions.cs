using Edatadoc.Access.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Edatadoc.Access.Infrastructure;

/// <summary>
/// Câblage DI du Bounded Context BC-08 (Access &amp; Confidentiality) — CONTRAT TRANSVERSE, enregistré EN
/// PREMIER par la racine de composition (ADR-012 §1). Expose les primitives partagées consommées par
/// toutes les autres lanes :
/// <list type="bullet">
///   <item><see cref="IClock"/> (horloge serveur) — <c>TryAdd</c>, autres modules ne l'écrasent pas ;</item>
///   <item><see cref="IAccessProfileStore"/> et <see cref="IConfidentialityPolicyStore"/> — référentiels
///     BC-08 (source de vérité du cloisonnement C3, SEC-REQ-32) ;</item>
///   <item><see cref="AccessModule"/> (composition root : Guard, ModeGuard, Login, Administration).</item>
/// </list>
///
/// POINTS D'INTÉGRATION fournis par le host (NON enregistrés ici) : <see cref="IAccessAuditSink"/> (sink
/// d'audit unique BC-10) et <see cref="ISystemEnvironment"/> (adaptateur réel du host, barrière A-SIM).
/// Idempotence via <c>TryAdd*</c>.
/// </summary>
public static class AccessModuleExtensions
{
    /// <summary>
    /// Enregistre BC-08. <paramref name="registerSimulatedLogin"/> pilote la barrière A-SIM (ADR-012 §4) :
    /// à <c>false</c> (environnement Production), le chemin de login simulé n'est PAS exposé (défense en
    /// profondeur au-dessus de <c>SimulatedModeGuard</c>).
    /// </summary>
    public static IServiceCollection AddAccessModule(this IServiceCollection services, bool registerSimulatedLogin = true)
    {
        // Primitive transverse : horloge serveur partagée (SEC-REQ-17).
        services.TryAddSingleton<IClock, SystemClock>();

        // Référentiels BC-08 (source de vérité) — singletons in-memory au MVP NonProduction ; l'adaptateur
        // EF Core (schéma access) les remplacera par config sans toucher au domaine.
        services.TryAddSingleton<IAccessProfileStore, InMemoryAccessProfileStore>();
        services.TryAddSingleton<IConfidentialityPolicyStore, InMemoryConfidentialityPolicyStore>();

        // Composition root BC-08. Consomme les ports transverses fournis par le host (audit + environnement).
        services.TryAddSingleton(sp => new AccessModule(
            audit: sp.GetRequiredService<IAccessAuditSink>(),
            environment: sp.GetRequiredService<ISystemEnvironment>(),
            clock: sp.GetRequiredService<IClock>(),
            profiles: sp.GetRequiredService<IAccessProfileStore>(),
            confidentiality: sp.GetRequiredService<IConfidentialityPolicyStore>()));

        // Frontières transverses réutilisées par d'autres lanes, exposées à partir du composition root.
        services.TryAddSingleton(sp => sp.GetRequiredService<AccessModule>().Guard);
        services.TryAddSingleton(sp => sp.GetRequiredService<AccessModule>().ModeGuard);

        if (registerSimulatedLogin)
            services.TryAddSingleton(sp => sp.GetRequiredService<AccessModule>().Login);

        return services;
    }
}

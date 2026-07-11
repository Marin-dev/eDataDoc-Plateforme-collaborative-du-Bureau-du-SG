using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Application.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.SignOff.Infrastructure;

/// <summary>
/// Câblage DI du module BC-05 (Approval &amp; Sign-off). Enregistre le composition root
/// <see cref="SignOffModule"/>. Frontières transverses fournies par le host :
/// <list type="bullet">
///   <item><see cref="ISignOffAuditSink"/> — sink d'audit unique (BC-10) ;</item>
///   <item><see cref="ISignOffNotificationPort"/> — centre de notifications (BC-09) ;</item>
///   <item><see cref="IFrozenVersionChecker"/> — version figée (BC-04).</item>
/// </list>
/// L'autorisation (<see cref="ISignOffAuthorization"/>) reste au défaut rôle du module ; l'adaptateur BC-08
/// réel la remplacera à l'intégration. Idempotence via <c>TryAdd*</c>.
/// </summary>
public static class SignOffModuleExtensions
{
    /// <summary>Enregistre BC-05 avec le référentiel in-memory (MVP NonProduction). L'adaptateur EF Core
    /// (schéma <c>signoff</c>) le remplacera par config sans toucher au domaine.</summary>
    public static IServiceCollection AddSignOffModule(this IServiceCollection services)
    {
        services.TryAddSingleton(sp => new SignOffModule(
            audit: sp.GetRequiredService<ISignOffAuditSink>(),
            notifications: sp.GetRequiredService<ISignOffNotificationPort>(),
            versionChecker: sp.GetRequiredService<IFrozenVersionChecker>()));
        return services;
    }
}

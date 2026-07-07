using Edatadoc.Access.Application;
using EDataDoc.Modules.Knowledge.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.Knowledge.Infrastructure;

/// <summary>
/// Câblage DI du module BC-06 (Knowledge &amp; Archive). Enregistre le composition root
/// <see cref="KnowledgeModule"/>. Frontières fournies par le host :
/// <list type="bullet">
///   <item><see cref="IKnowledgeAuditSink"/> — sink d'audit unique (BC-10) ;</item>
///   <item><see cref="IMissionAccessPolicy"/>, <see cref="IKnowledgeAccessPolicy"/> — BC-08 ;</item>
///   <item><see cref="IMissionArchivalContextProvider"/>, <see cref="IReuseTargetGateway"/> — BC-02 ;</item>
///   <item><see cref="ICalendarLinkRedirector"/> — BC-01/BC-02.</item>
/// </list>
/// Idempotence via <c>TryAdd*</c>.
/// </summary>
public static class KnowledgeModuleExtensions
{
    /// <summary>Enregistre BC-06 avec les stores in-memory (MVP NonProduction). Les adaptateurs EF Core
    /// (schéma <c>knowledge</c>) les remplaceront par config sans toucher au domaine.</summary>
    public static IServiceCollection AddKnowledgeModule(this IServiceCollection services)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddSingleton(sp => new KnowledgeModule(
            audit: sp.GetRequiredService<IKnowledgeAuditSink>(),
            missionAccess: sp.GetRequiredService<IMissionAccessPolicy>(),
            knowledgeAccess: sp.GetRequiredService<IKnowledgeAccessPolicy>(),
            archivalContext: sp.GetRequiredService<IMissionArchivalContextProvider>(),
            calendar: sp.GetRequiredService<ICalendarLinkRedirector>(),
            reuseGateway: sp.GetRequiredService<IReuseTargetGateway>(),
            clock: sp.GetRequiredService<IClock>()));
        return services;
    }
}

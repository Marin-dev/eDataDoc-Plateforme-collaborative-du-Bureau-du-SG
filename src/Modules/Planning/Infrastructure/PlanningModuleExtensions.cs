using Edatadoc.Access.Application;
using EDataDoc.Modules.Planning.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.Planning.Infrastructure;

/// <summary>
/// Câblage DI du module BC-01 (Planning &amp; Calendar). Auto-contenu : enregistre le composition root
/// <see cref="PlanningModule"/> et l'expose. La frontière d'audit (BC-10) est fournie par le host via
/// <see cref="IPlanningAuditSink"/> (sink unique). Idempotence via <c>TryAdd*</c>.
/// </summary>
public static class PlanningModuleExtensions
{
    /// <summary>Enregistre BC-01 avec le store in-memory (MVP NonProduction). L'adaptateur EF Core (schéma
    /// <c>planning</c>) le remplacera par config sans toucher au domaine.</summary>
    public static IServiceCollection AddPlanningModule(this IServiceCollection services)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddSingleton(sp => new PlanningModule(
            audit: sp.GetRequiredService<IPlanningAuditSink>(),
            clock: sp.GetRequiredService<IClock>(),
            // ADR-037 : prise BC-01 → BC-02 pour la cohérence meetingCount (union). Optionnelle : sans adaptateur
            // réel (tests isolés), un no-op est utilisé — la gestion des réunions reste fonctionnelle côté BC-01.
            missionMeetingRefSink: sp.GetService<IMissionMeetingRefSink>()));
        return services;
    }
}

using Edatadoc.Access.Application;
using EDataDoc.Modules.Mission.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.Mission.Infrastructure;

/// <summary>
/// Câblage DI du module BC-02 (Mission Orchestration). Enregistre le composition root
/// <see cref="MissionModule"/>. Les frontières possédées par d'autres lanes sont fournies par le host
/// (prises inter-BC in-process, ADR-012 §2) et résolues ici depuis le conteneur :
/// <list type="bullet">
///   <item><see cref="IMissionAuditSink"/> — sink d'audit unique (BC-10) ;</item>
///   <item><see cref="IEngagementStateProvider"/> — état de provisioning (BC-01) ;</item>
///   <item><see cref="IDomainConfidentialityPolicy"/>, <see cref="IMissionAccessPolicy"/> — BC-08 ;</item>
///   <item><see cref="IFinalDocumentPreviewProvider"/> — aperçu in-app (BC-04).</item>
/// </list>
/// Idempotence via <c>TryAdd*</c>.
/// </summary>
public static class MissionModuleExtensions
{
    /// <summary>Enregistre BC-02 avec le store in-memory (MVP NonProduction). L'adaptateur EF Core (schéma
    /// <c>mission</c>) le remplacera par config sans toucher au domaine.</summary>
    public static IServiceCollection AddMissionModule(this IServiceCollection services)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddSingleton(sp => new MissionModule(
            audit: sp.GetRequiredService<IMissionAuditSink>(),
            engagements: sp.GetRequiredService<IEngagementStateProvider>(),
            domainPolicy: sp.GetRequiredService<IDomainConfidentialityPolicy>(),
            accessPolicy: sp.GetRequiredService<IMissionAccessPolicy>(),
            previews: sp.GetRequiredService<IFinalDocumentPreviewProvider>(),
            clock: sp.GetRequiredService<IClock>(),
            // Garde de transmission US-052 : adaptateur host réel s'il est enregistré, sinon défaut FAIL-CLOSED
            // (jamais permissif faute de câblage). Résolution optionnelle → pas de dépendance dure BC-02→BC-04/05.
            transmissionGuard: sp.GetService<IMissionTransmissionGuard>(),
            // ADR-037 (R-MTG-03) : propagation des réunions de l'engagement à la mission au provisioning.
            // Optionnelle → pas de dépendance dure BC-02 → BC-01 ; sans adaptateur host réel, no-op.
            meetingPropagation: sp.GetService<IMissionMeetingPropagation>()));
        return services;
    }
}

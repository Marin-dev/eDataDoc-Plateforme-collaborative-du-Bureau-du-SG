using Edatadoc.Access.Application;
using EDataDoc.Modules.Requests.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.Requests.Infrastructure;

/// <summary>
/// Câblage DI du module BC-03 (Input Request &amp; Contribution). Enregistre le composition root
/// <see cref="RequestsModule"/>. Frontières fournies par le host :
/// <list type="bullet">
///   <item><see cref="IRequestsAuditSink"/> — sink d'audit unique (BC-10) ;</item>
///   <item><see cref="INotificationTaskSource"/> — tâches du centre de notifications (BC-09).</item>
/// </list>
/// L'antimalware (<see cref="IAttachmentScanner"/>) reste au défaut MVP de conformité du module ;
/// l'adaptateur Defender/Graph réel (DEC-0053) est un seam @devops. Idempotence via <c>TryAdd*</c>.
/// </summary>
public static class RequestsModuleExtensions
{
    /// <summary>Enregistre BC-03 avec les stores in-memory (MVP NonProduction). Les adaptateurs EF Core
    /// (schéma <c>requests</c>) les remplaceront par config sans toucher au domaine.</summary>
    /// <param name="enableAttachmentContentStore">
    /// ADR-039 : quand <c>true</c> (NonProduction), branche le content store EN MÉMOIRE (les octets réels des
    /// pièces jointes sont persistés et relisibles → aperçu in-app). Quand <c>false</c> (Production/défaut),
    /// le module reste FAIL-CLOSED (aucun octet stocké ni servi — DEC-0077).
    /// </param>
    public static IServiceCollection AddRequestsModule(
        this IServiceCollection services, bool enableAttachmentContentStore = false)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddSingleton(sp => new RequestsModule(
            audit: sp.GetRequiredService<IRequestsAuditSink>(),
            notifications: sp.GetRequiredService<INotificationTaskSource>(),
            clock: sp.GetRequiredService<IClock>(),
            // Émission plateforme BC-09 fournie par le host quand disponible (réel), sinon no-op (défaut module).
            notificationEmitter: sp.GetService<IRequestsNotificationPort>(),
            // Rattachement mission BC-02 (compteur « Demandes d'inputs » US-021) fourni par le host quand
            // disponible (réel), sinon no-op (défaut module) : aucune dépendance dure de BC-03 vers BC-02.
            missionLink: sp.GetService<IMissionRequestLinkPort>(),
            // US-046 : politique de sûreté des liens fichier (NonProduction relâche file:/UNC). Fournie par
            // le composition root host ; sinon défaut fail-safe https only.
            linkPolicy: sp.GetService<Edatadoc.Access.Domain.ILinkSchemePolicy>(),
            // ADR-039 : content store des octets — en mémoire seulement en NonProduction ; sinon fail-closed.
            attachmentContentStore: enableAttachmentContentStore ? new InMemoryAttachmentContentStore() : null));
        return services;
    }
}

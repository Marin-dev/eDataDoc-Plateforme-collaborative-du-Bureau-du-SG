using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.Documents.Infrastructure;

/// <summary>
/// Câblage DI du module BC-04 (Document Production &amp; Assembly). Enregistre le composition root
/// <see cref="DocumentsModule"/>. Frontières fournies par le host :
/// <list type="bullet">
///   <item><see cref="IContributionCatalog"/> — catalogue des Contributions (BC-03) ;</item>
///   <item><see cref="IDocumentsAuditSink"/> — sink d'audit unique (BC-10) ;</item>
///   <item><see cref="ISignOffGateway"/> — workflow de sign-off (BC-05) ;</item>
///   <item><see cref="IMissionAuthorization"/> — autorisation « sur la mission » fail-closed (R-G5-06) ;</item>
///   <item><see cref="AuthorizationMatrix"/> + <see cref="IConfidentialityPolicyStore"/> — BC-08.</item>
/// </list>
/// L'antimalware (<see cref="IFinalDocumentScanner"/>) reste au défaut MVP de conformité ; l'adaptateur
/// Defender/Graph réel (DEC-0053) est un seam @devops. Idempotence via <c>TryAdd*</c>.
/// </summary>
public static class DocumentsModuleExtensions
{
    /// <summary>Enregistre BC-04 avec le store in-memory (MVP NonProduction). L'adaptateur EF Core (schéma
    /// <c>documents</c>) le remplacera par config sans toucher au domaine.</summary>
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services)
    {
        services.TryAddSingleton<IClock, SystemClock>();

        // Matrice d'autorisation BC-08 : partagée si non déjà fournie par le composition root Access.
        services.TryAddSingleton(AuthorizationMatrix.Default());

        services.TryAddSingleton(sp => new DocumentsModule(
            contributionCatalog: sp.GetRequiredService<IContributionCatalog>(),
            audit: sp.GetRequiredService<IDocumentsAuditSink>(),
            signOff: sp.GetRequiredService<ISignOffGateway>(),
            missionAuthorization: sp.GetRequiredService<IMissionAuthorization>(),
            authorizationMatrix: sp.GetRequiredService<AuthorizationMatrix>(),
            confidentiality: sp.GetRequiredService<IConfidentialityPolicyStore>(),
            clock: sp.GetRequiredService<IClock>(),
            // US-046 : politique de sûreté des liens fichier (NonProduction relâche file:/UNC). Fournie par
            // le composition root host ; sinon défaut fail-safe https only.
            linkPolicy: sp.GetService<ILinkSchemePolicy>(),
            // US-045 : fournisseur du texte inline des Contributions pour l'aperçu structuré (ADR-030). Fourni
            // par le host (lecture BC-03 par identité) ; sinon le module se rabat sur le catalogue des retenables.
            contributionText: sp.GetService<IContributionTextProvider>()));
        return services;
    }
}

using Edatadoc.Access.Application;
using EDataDoc.Modules.Search.Application;
using EDataDoc.Modules.Search.Application.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EDataDoc.Modules.Search.Infrastructure;

/// <summary>
/// Câblage DI du module BC-07 (Search &amp; Discovery). Auto-contenu : n'enregistre QUE les services de
/// ce module.
///
/// POINTS D'INTÉGRATION (contrats possédés par d'AUTRES lanes — NON réécrits ici) :
/// <list type="bullet">
///   <item><see cref="IConfidentialityPolicyStore"/> et <see cref="IClock"/> proviennent de BC-08
///     (Access) : enregistrés en <c>TryAdd</c> pour ne pas écraser le câblage transverse existant.</item>
///   <item><see cref="ISearchAuditSink"/> est fourni par la lane BC-10 (journal append-only) et
///     <see cref="ISearchUserProfileProvider"/> par la composition BC-08 (session → AccessProfile) :
///     ils ne sont PAS enregistrés ici (adaptateurs transverses).</item>
///   <item>L'adaptateur d'index réel (techno de recherche légère G3) remplacera l'in-memory sans
///     toucher au domaine : voir <see cref="AddSearchModuleInMemory"/>.</item>
/// </list>
/// </summary>
public static class SearchModuleExtensions
{
    /// <summary>Enregistre les services applicatifs du module (hors store d'index).</summary>
    public static IServiceCollection AddSearchModuleCore(this IServiceCollection services)
    {
        // Primitive partagée BC-08 : ne pas écraser une registration transverse existante.
        services.TryAddSingleton<IClock, SystemClock>();

        services.TryAddScoped<ISearchAccessPolicy, ScopeConfidentialitySearchPolicy>();
        services.AddScoped<SearchService>();
        return services;
    }

    /// <summary>Variante MVP : index en mémoire (frontière de résidence garantie, aucune techno externe).</summary>
    public static IServiceCollection AddSearchModuleInMemory(this IServiceCollection services)
    {
        services.TryAddSingleton<ISearchIndexStore, InMemorySearchIndexStore>();
        return services.AddSearchModuleCore();
    }
}

using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Modules.Search.Application.Ports;

/// <summary>
/// PORT vers l'index de recherche léger (read model BC-07). L'adaptateur reste DANS la frontière de
/// résidence des données (SEC-REQ-23) : au MVP un index en mémoire ; la techno concrète de recherche
/// légère (full-text Azure SQL ou équivalent) est déléguée à @architecte-technique en G3 et branchée
/// ici SANS toucher au domaine (point d'intégration, cf. note d'implémentation).
///
/// Le store peut lever <see cref="SearchEngineUnavailableException"/> si le moteur est indisponible :
/// la couche application NE renvoie alors AUCUN résultat partiel (état Erreur + retry côté front).
/// </summary>
public interface ISearchIndexStore
{
    /// <summary>
    /// Renvoie les entrées candidates correspondant au terme (matching léger, non-IA). Le filtrage par
    /// DROITS n'est PAS de la responsabilité du store : il est appliqué ensuite par la garde serveur.
    /// </summary>
    Task<IReadOnlyList<SearchIndexEntry>> QueryAsync(SearchTerm term, CancellationToken cancellationToken);
}

using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Search.Application.Ports;
using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Modules.Search.Application;

/// <summary>
/// Service applicatif de RECHERCHE légère cloisonnée (US-080, BC-07 read-only).
///
/// Chaîne de traitement (l'ordre garantit qu'aucune donnée non autorisée ne fuit) :
/// <list type="number">
///   <item><b>Validation serveur</b> : le terme brut est normalisé et borné (<see cref="SearchTerm"/>)
///     — le client ne peut pas contourner ces bornes (SEC-REQ-05).</item>
///   <item><b>Matching léger local</b> : l'index renvoie des candidats par sous-chaîne (R-SRC-01,
///     non-IA, aucune sortie de la frontière de résidence — SEC-REQ-23).</item>
///   <item><b>Filtrage par droits SERVEUR</b> : chaque candidat est confronté à
///     <see cref="ISearchAccessPolicy"/> (Department + Confidentiality Level + Role, refus par défaut,
///     R-SRC-02). Une entrée hors périmètre est écartée AVANT toute projection ou comptage — pas de
///     fuite d'existence (AB-06).</item>
///   <item><b>Journalisation d'audit</b> : auteur, horodatage serveur, requête normalisée, nombre de
///     résultats AUTORISÉS — jamais de contenu confidentiel (SEC-REQ-10).</item>
/// </list>
/// Si l'index est indisponible, <see cref="SearchEngineUnavailableException"/> remonte : aucun résultat
/// partiel non filtré n'est renvoyé (état Erreur + retry côté front).
/// </summary>
public sealed class SearchService
{
    private readonly ISearchIndexStore _index;
    private readonly ISearchAccessPolicy _policy;
    private readonly ISearchAuditSink _audit;
    private readonly IClock _clock;

    public SearchService(
        ISearchIndexStore index,
        ISearchAccessPolicy policy,
        ISearchAuditSink audit,
        IClock clock)
    {
        _index = index ?? throw new ArgumentNullException(nameof(index));
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Exécute une recherche pour le lecteur courant. Lève <see cref="SearchValidationException"/> si la
    /// requête est invalide, <see cref="SearchEngineUnavailableException"/> si le moteur est indisponible.
    /// </summary>
    public async Task<SearchResults> SearchAsync(
        AccessProfile reader,
        SearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(query);

        // 1. Validation + normalisation serveur (peut lever SearchValidationException).
        var term = SearchTerm.Create(query.RawTerm);

        // 2. Matching léger local (peut lever SearchEngineUnavailableException — remontée telle quelle).
        var candidates = await _index.QueryAsync(term, cancellationToken);

        // 3. Filtrage par droits AVANT projection/comptage (non-fuite d'existence — AB-06, R-SRC-02).
        var authorized = candidates.Where(entry => _policy.CanSee(reader, entry)).ToList();

        // 4. Pagination bornée après filtrage (le comptage total reste sur les seules entrées autorisées).
        var page = authorized
            .Take(query.NormalizedMaxResults)
            .Select(SearchResultView.From)
            .ToList();

        // 5. Journalisation d'audit : requête normalisée + nombre de résultats AUTORISÉS, sans contenu.
        _audit.Record(new SearchAuditEntry(
            TimestampUtc: _clock.UtcNow,
            ProfileId: reader.ProfileId,
            NormalizedQuery: term.Value,
            ResultCount: authorized.Count));

        return new SearchResults(term.Value, page, authorized.Count);
    }
}

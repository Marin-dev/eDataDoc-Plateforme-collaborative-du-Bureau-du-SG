using EDataDoc.Modules.Search.Application;
using EDataDoc.Modules.Search.Application.Ports;
using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Modules.Search.Infrastructure;

/// <summary>
/// Adaptateur d'index en mémoire (MVP / support de test). Reste ENTIÈREMENT dans la frontière de
/// résidence des données : aucun appel réseau, aucun service externe ou IA (R-SRC-01, SEC-REQ-23). Le
/// matching est délégué à <see cref="SearchIndexEntry.Matches"/> (sous-chaîne, léger).
///
/// L'index est alimenté par les BC producteurs via <see cref="Upsert"/> (au MVP : amorçage ; à terme :
/// projection d'événements de domaine comme MissionReportPublished). La techno concrète de recherche
/// légère (full-text Azure SQL ou équivalent) reste un point d'intégration G3 (@architecte-technique) :
/// remplacer cet adaptateur ne touche NI le domaine NI l'application (ports inchangés).
///
/// Un basculement <see cref="Unavailable"/> simule l'indisponibilité du moteur (scénario État Erreur).
/// </summary>
public sealed class InMemorySearchIndexStore : ISearchIndexStore
{
    private readonly Dictionary<string, SearchIndexEntry> _entries = new(StringComparer.Ordinal);

    /// <summary>Quand vrai, toute requête lève <see cref="SearchEngineUnavailableException"/> (test État Erreur).</summary>
    public bool Unavailable { get; set; }

    /// <summary>Ajoute ou remplace une entrée d'index (projection depuis un BC producteur).</summary>
    public void Upsert(SearchIndexEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entries[entry.EntryId] = entry;
    }

    public Task<IReadOnlyList<SearchIndexEntry>> QueryAsync(SearchTerm term, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(term);
        cancellationToken.ThrowIfCancellationRequested();

        if (Unavailable)
            throw new SearchEngineUnavailableException("L'index de recherche est temporairement indisponible.");

        // Copie défensive (copy-on-read) : l'appelant ne peut pas muter l'index. Le filtrage par DROITS
        // n'est PAS fait ici (responsabilité de la garde serveur, en aval).
        IReadOnlyList<SearchIndexEntry> matches = _entries.Values
            .Where(entry => entry.Matches(term))
            .ToList();

        return Task.FromResult(matches);
    }
}

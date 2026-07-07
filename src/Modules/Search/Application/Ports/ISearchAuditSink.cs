namespace EDataDoc.Modules.Search.Application.Ports;

/// <summary>
/// Entrée d'audit d'une recherche (US-080 exigence de journalisation). Porte le STRICT minimum :
/// auteur, horodatage serveur, requête NORMALISÉE et nombre de résultats — jamais un titre, un extrait
/// ou une métadonnée d'objet confidentiel (SEC-REQ-10). La requête normalisée est déjà dépourvue de
/// caractères de contrôle (cf. <c>SearchTerm</c>).
/// </summary>
/// <param name="TimestampUtc">Horodatage SERVEUR (jamais client).</param>
/// <param name="ProfileId">Identifiant du profil auteur de la recherche.</param>
/// <param name="NormalizedQuery">Terme normalisé recherché (sans contenu confidentiel).</param>
/// <param name="ResultCount">Nombre de résultats AUTORISÉS renvoyés (après filtrage par droits).</param>
public sealed record SearchAuditEntry(
    DateTimeOffset TimestampUtc,
    string ProfileId,
    string NormalizedQuery,
    int ResultCount);

/// <summary>
/// PORT vers le journal d'audit append-only (BC-10, contrat TRANSVERSE possédé par une AUTRE lane).
/// BC-07 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur réel est fourni par la
/// lane BC-10 lors de la consolidation. Ici, seuls des doubles (test / no-op) existent.
/// </summary>
public interface ISearchAuditSink
{
    void Record(SearchAuditEntry entry);
}

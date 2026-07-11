using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Search.Domain;

/// <summary>
/// Read model `SearchIndexEntry` (domain-model.md §BC-07). Projection DÉNORMALISÉE et immuable
/// alimentée par les BC producteurs (BC-02 missions, BC-04/06 documents & Knowledge Centre) via des
/// événements de domaine ; BC-07 ne possède aucune donnée métier, seulement cet index de recherche.
///
/// Le cloisonnement voyage AVEC l'entrée : <see cref="OwnerDepartment"/> (Department propriétaire) et
/// <see cref="Confidentiality"/> permettent au filtre serveur (R-SRC-02) de décider la visibilité SANS
/// jamais exposer une entrée hors périmètre. Le matching (R-SRC-01) est purement local et léger :
/// sous-chaîne sur le texte indexé, aucun service externe, aucune IA.
/// </summary>
/// <param name="EntryId">Identifiant stable de l'entrée d'index.</param>
/// <param name="Kind">Type d'objet (Mission | Document | Person | KnowledgeItem).</param>
/// <param name="Title">Titre affichable de l'objet (métadonnée ; jamais un extrait de contenu confidentiel).</param>
/// <param name="Keywords">Métadonnées indexées supplémentaires (référence de mission, mots-clés) — matching uniquement.</param>
/// <param name="OwnerDepartment">Department propriétaire (cloisonnement), ou null si l'entrée n'est pas cloisonnée.</param>
/// <param name="Confidentiality">Niveau de confidentialité de l'objet (C0..C3).</param>
/// <param name="MissionRef">Référence de mission d'origine, si applicable.</param>
/// <param name="SourceBoundedContext">BC producteur (ex. "BC-06") — traçabilité, jamais renvoyé au client.</param>
/// <param name="IsAuthoritative">
/// Marqueur « faisant foi » (US-080, spec recherche.md l.42) : l'objet indexé est la version de référence —
/// un Mission Report PUBLIÉ (BC-06 n'indexe que les reports Published, R-REP-02) ou une version de document
/// faisant foi (isCurrentSourceOfTruth). Sert à afficher le badge « Publié / Version faisant foi » (RUX3).
/// Défaut <c>false</c> (rétrocompatible : aucun call-site existant à modifier).
/// </param>
public sealed record SearchIndexEntry(
    string EntryId,
    SearchKind Kind,
    string Title,
    IReadOnlyList<string> Keywords,
    Department? OwnerDepartment,
    ConfidentialityLevel Confidentiality,
    string? MissionRef,
    string SourceBoundedContext,
    bool IsAuthoritative = false)
{
    /// <summary>
    /// Matching léger et déterministe (R-SRC-01) : l'entrée correspond si CHAQUE jeton du terme est
    /// présent (sous-chaîne, casse insensible) dans le texte indexé (titre + mots-clés). Aucun ranking
    /// sémantique, aucune expansion — reporté en phase 2.
    /// </summary>
    public bool Matches(SearchTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);

        // Texte indexé = titre + mots-clés + référence de mission, normalisé une seule fois.
        var haystack = string.Join(
            ' ',
            new[] { Title }.Concat(Keywords).Append(MissionRef ?? string.Empty))
            .ToLowerInvariant();

        foreach (var token in term.Tokens)
        {
            if (!haystack.Contains(token, StringComparison.Ordinal))
                return false;
        }
        return term.Tokens.Count > 0;
    }
}

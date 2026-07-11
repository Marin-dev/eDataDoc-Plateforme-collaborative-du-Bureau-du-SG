namespace EDataDoc.Modules.Search.Application;

/// <summary>
/// Résultat d'une recherche : les entrées AUTORISÉES (déjà filtrées serveur) et le nombre annoncé à la
/// région live d'accessibilité (R3). <see cref="NormalizedQuery"/> est la forme réellement exécutée et
/// journalisée. Un résultat vide n'est PAS une erreur : le front affiche l'état Vide guidant.
/// </summary>
/// <param name="NormalizedQuery">Terme normalisé exécuté (aligné avec la ligne d'audit).</param>
/// <param name="Items">Résultats autorisés, bornés par la pagination.</param>
/// <param name="TotalAuthorized">Nombre total de résultats autorisés (avant troncature de pagination).</param>
public sealed record SearchResults(
    string NormalizedQuery,
    IReadOnlyList<SearchResultView> Items,
    int TotalAuthorized)
{
    public bool IsEmpty => Items.Count == 0;
}

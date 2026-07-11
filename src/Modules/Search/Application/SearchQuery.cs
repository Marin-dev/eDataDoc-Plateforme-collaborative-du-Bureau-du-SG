namespace EDataDoc.Modules.Search.Application;

/// <summary>
/// Critères d'une recherche légère, BORNÉS côté serveur (US-080 exigence de validation / pagination).
/// Le terme brut est normalisé et validé par le domaine (<c>SearchTerm</c>) ; ici on borne uniquement
/// la pagination pour éviter l'abus (renvoi massif). Le client ne peut pas dépasser le plafond dur.
/// </summary>
public sealed class SearchQuery
{
    /// <summary>Nombre de résultats renvoyés par défaut.</summary>
    public const int DefaultMaxResults = 50;

    /// <summary>Plafond dur (anti-abus / anti-surcharge).</summary>
    public const int HardMaxResults = 200;

    /// <summary>Saisie brute de l'utilisateur (validée/normalisée par le domaine).</summary>
    public required string RawTerm { get; init; }

    /// <summary>Nombre maximal de résultats souhaité (borné par <see cref="HardMaxResults"/>).</summary>
    public int MaxResults { get; init; } = DefaultMaxResults;

    /// <summary>Valeur de pagination effectivement appliquée (1..<see cref="HardMaxResults"/>).</summary>
    public int NormalizedMaxResults => MaxResults <= 0 ? DefaultMaxResults : Math.Min(MaxResults, HardMaxResults);
}

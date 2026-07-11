namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// Critères de lecture du centre de notifications, bornés (anti-surcharge : jamais un flux plat
/// illimité — RUX6). Le filtrage par droits (PermissionScope) est appliqué APRÈS lecture, par la
/// couche application ; ce critère ne porte que le périmètre technique de requête.
/// </summary>
public sealed class NotificationQuery
{
    /// <summary>Borne de sécurité sur le nombre de notifications lues.</summary>
    public const int DefaultMaxResults = 100;

    /// <summary>Plafond dur (anti-surcharge / anti-abus).</summary>
    public const int HardMaxResults = 500;

    /// <summary>Restreint éventuellement à une mission (regroupement RUX6).</summary>
    public string? MissionId { get; init; }

    /// <summary>Nombre maximal souhaité (borné par <see cref="HardMaxResults"/>).</summary>
    public int MaxResults { get; init; } = DefaultMaxResults;

    /// <summary>Valeur normalisée effectivement appliquée par le store (1..<see cref="HardMaxResults"/>).</summary>
    public int NormalizedMaxResults => MaxResults <= 0 ? DefaultMaxResults : Math.Min(MaxResults, HardMaxResults);
}

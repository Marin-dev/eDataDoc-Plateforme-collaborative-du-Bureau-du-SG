using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>
/// Paramètres BORNÉS du parcours du Knowledge Centre (US-081 — Back l.37 / SEC l.31 / NFR l.27).
///
/// La validation/bornage est faite CÔTÉ SERVEUR via <see cref="Normalized"/> : un client ne peut ni
/// demander une page absurde ni une taille de page non bornée (défense NFR volume + abus). La facette
/// <see cref="Category"/> est optionnelle ; une valeur inconnue est simplement IGNORÉE en amont (l'endpoint
/// n'en construit une que si l'enum parse) — jamais une erreur qui fuiterait l'ensemble des valeurs valides.
/// </summary>
public sealed record KnowledgeCentreBrowseQuery
{
    /// <summary>Taille de page par défaut : couvre le volume MVP en une page (compteurs par catégorie exacts).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Plafond dur de la taille de page (borne anti-abus / NFR volume).</summary>
    public const int MaxPageSize = 100;

    /// <summary>Page demandée (1-based). Bornée à >= 1 par <see cref="Normalized"/>.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Taille de page. Bornée à [1, <see cref="MaxPageSize"/>] par <see cref="Normalized"/>.</summary>
    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Facette catégorie optionnelle (déjà validée en amont : null = toutes les catégories).</summary>
    public KnowledgeCategory? Category { get; init; }

    /// <summary>Défaut sûr : page 1, taille par défaut, toutes catégories.</summary>
    public static KnowledgeCentreBrowseQuery Default => new();

    /// <summary>Renvoie une copie BORNÉE (page >= 1 ; pageSize dans [1, MaxPageSize]).</summary>
    public KnowledgeCentreBrowseQuery Normalized() => this with
    {
        Page = Page < 1 ? 1 : Page,
        PageSize = PageSize < 1 ? DefaultPageSize : (PageSize > MaxPageSize ? MaxPageSize : PageSize),
    };
}

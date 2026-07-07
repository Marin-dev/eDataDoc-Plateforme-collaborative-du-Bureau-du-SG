namespace EDataDoc.Modules.Search.Domain;

/// <summary>
/// Value Object : terme de recherche NORMALISÉ et VALIDÉ côté serveur (US-080 exigence de validation).
///
/// Normalisation légère et déterministe (R-SRC-01, non-IA) : trim, minuscules invariantes, espaces
/// internes compactés. Aucune expansion sémantique, aucun appel externe. La forme normalisée sert à
/// la fois au matching et à la journalisation d'audit (requête normalisée, sans contenu confidentiel).
///
/// Bornes de sécurité (refus par défaut sur entrée hors bornes) :
/// <list type="bullet">
///   <item>longueur 1..<see cref="MaxLength"/> après normalisation ;</item>
///   <item>aucun caractère de contrôle (anti-injection de séquences de log / requête).</item>
/// </list>
/// </summary>
public sealed record SearchTerm
{
    /// <summary>Longueur maximale d'un terme normalisé (borne anti-abus, alignée sur des libellés courts).</summary>
    public const int MaxLength = 200;

    /// <summary>Forme normalisée (minuscules, espaces compactés) — utilisée pour le matching ET l'audit.</summary>
    public string Value { get; }

    /// <summary>Jetons non vides de la forme normalisée (matching léger « tous les jetons présents »).</summary>
    public IReadOnlyList<string> Tokens { get; }

    private SearchTerm(string value, IReadOnlyList<string> tokens)
    {
        Value = value;
        Tokens = tokens;
    }

    /// <summary>
    /// Valide et normalise une saisie brute. Lève <see cref="SearchValidationException"/> si l'entrée
    /// est vide ou hors bornes — le client ne peut jamais contourner ces bornes (validation serveur).
    /// </summary>
    public static SearchTerm Create(string? raw)
    {
        if (raw is null)
            throw new SearchValidationException("La requête de recherche est requise.");

        foreach (var ch in raw)
        {
            // Anti-injection : aucun caractère de contrôle (y compris retours ligne — cohérence des logs d'audit).
            if (char.IsControl(ch))
                throw new SearchValidationException("La requête contient des caractères non autorisés.");
        }

        // Normalisation légère : compaction des espaces + minuscules invariantes (déterministe, non-IA).
        var tokens = raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(tok => tok.ToLowerInvariant())
            .ToArray();

        var normalized = string.Join(' ', tokens);

        if (normalized.Length == 0)
            throw new SearchValidationException("La requête de recherche est vide.");

        if (normalized.Length > MaxLength)
            throw new SearchValidationException($"La requête dépasse {MaxLength} caractères.");

        return new SearchTerm(normalized, tokens);
    }

    public override string ToString() => Value;
}

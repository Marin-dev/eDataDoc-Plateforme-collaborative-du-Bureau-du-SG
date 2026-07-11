namespace Edatadoc.Access.Domain;

/// <summary>
/// Politique de sûreté des liens/chemins de fichier (US-046 / DEC-0109). Décide, DEPUIS LE COMPOSITION
/// ROOT (jamais depuis le domaine), si le schéma <c>file:</c>/UNC local est autorisé : vrai en
/// <b>NonProduction uniquement</b> (chemins locaux de dev) ; faux en Production (URL SharePoint https).
/// Le domaine ne connaît PAS l'environnement : il reçoit la décision via ce port (ADR-012 §composition root).
/// </summary>
public interface ILinkSchemePolicy
{
    /// <summary>Autoriser <c>file:</c> et les chemins UNC (<c>\\serveur\part\…</c>) — NonProduction seulement.</summary>
    bool AllowLocalFileScheme { get; }
}

/// <summary>Politique fixe (résolue une fois par le host). Défaut = posture Production fail-safe (https only).</summary>
public sealed class FixedLinkSchemePolicy : ILinkSchemePolicy
{
    public bool AllowLocalFileScheme { get; }

    public FixedLinkSchemePolicy(bool allowLocalFileScheme) => AllowLocalFileScheme = allowLocalFileScheme;

    /// <summary>
    /// Défaut fail-safe (SEC-REQ-02) : <b>https uniquement</b>, aucun chemin local. Utilisé quand aucun
    /// host ne fournit de politique (tests de domaine, seams). Le host relâche en NonProduction.
    /// </summary>
    public static FixedLinkSchemePolicy ProductionDefault { get; } = new(allowLocalFileScheme: false);
}

/// <summary>Résultat de validation d'un lien/chemin fichier (US-046). Valeur retenue = stockée <b>telle quelle</b>.</summary>
public sealed record LinkValidation(bool Accepted, string? Value, string? RejectionReason)
{
    /// <summary>Champ optionnel non renseigné : accepté, aucune valeur (pas de lien).</summary>
    public static LinkValidation Empty { get; } = new(true, null, null);

    public static LinkValidation Ok(string value) => new(true, value, null);
    public static LinkValidation Rejected(string reason) => new(false, null, reason);
}

/// <summary>
/// Validateur de schéma PARTAGÉ (US-046 / DEC-0109, Contrat 4.2). UNE seule implémentation serveur,
/// réutilisée par BC-03 (<c>Contribution</c>) et BC-04 (<c>DocumentVersion</c>) — aucune règle dupliquée.
///
/// Doctrine anti-injection (ADR-013, R-G5-01) : la valeur ACCEPTÉE est conservée <b>brute et canonique</b>
/// (« stockée telle quelle », DEC-0109) ; l'échappement anti-injection est appliqué au <b>sink de sortie</b>
/// (le front neutralise le href au rendu, jamais un lien actif dangereux). La validation ci-dessous ne
/// RÉÉCRIT pas la valeur : elle borne la longueur, refuse les caractères de contrôle et n'autorise qu'une
/// liste blanche de schémas d'affichage. Elle ne récupère JAMAIS le contenu pointé (distinct de l'aperçu).
/// </summary>
public static class SourceFileLinkValidator
{
    /// <summary>Borne de longueur (Contrat 4.2). Un lien plus long est rejeté (jamais tronqué).</summary>
    public const int MaxLength = 2048;

    /// <summary>
    /// Valide un lien/chemin fichier saisi par l'utilisateur. Renvoie <see cref="LinkValidation.Empty"/>
    /// pour une saisie vide (champ optionnel), la valeur telle quelle si le schéma est autorisé, ou un
    /// rejet motivé pour tout schéma dangereux (<c>javascript:</c>, <c>data:</c>, <c>vbscript:</c>, …),
    /// tout schéma hors liste blanche, un dépassement de longueur ou des caractères de contrôle.
    /// </summary>
    public static LinkValidation Validate(string? raw, ILinkSchemePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);

        if (string.IsNullOrWhiteSpace(raw))
            return LinkValidation.Empty;

        var trimmed = raw.Trim();

        if (trimmed.Length > MaxLength)
            return LinkValidation.Rejected($"Le lien dépasse la longueur maximale autorisée ({MaxLength} caractères).");

        if (ContainsControlCharacters(trimmed))
            return LinkValidation.Rejected("Le lien contient des caractères non imprimables non autorisés.");

        // Chemin UNC local (\\serveur\partage\…) : référence de fichier locale (dev). NonProduction seulement.
        if (trimmed.StartsWith(@"\\", StringComparison.Ordinal))
            return policy.AllowLocalFileScheme
                ? LinkValidation.Ok(trimmed)
                : LinkValidation.Rejected("Chemin local (UNC) non autorisé dans cet environnement.");

        var scheme = ExtractScheme(trimmed);
        if (scheme is null)
            return LinkValidation.Rejected("Lien invalide : un schéma explicite est requis (https).");

        return scheme switch
        {
            "https" => LinkValidation.Ok(trimmed),
            // file: (chemin local de dev, ex. file:///C:/…) — NonProduction uniquement.
            "file" => policy.AllowLocalFileScheme
                ? LinkValidation.Ok(trimmed)
                : LinkValidation.Rejected("Chemin local (file:) non autorisé dans cet environnement."),
            // Tout le reste (javascript, data, vbscript, http en clair, schémas exotiques) est refusé.
            _ => LinkValidation.Rejected($"Schéma de lien « {scheme}: » non autorisé (attendu : https).")
        };
    }

    /// <summary>
    /// Extrait le schéma (partie avant le premier <c>:</c>) et le normalise en minuscules, SEULEMENT s'il
    /// respecte la grammaire RFC 3986 (<c>ALPHA *( ALPHA / DIGIT / "+" / "-" / "." )</c>). Renvoie null si
    /// aucun schéma valide n'est présent (ex. chemin relatif) — traité comme un rejet par l'appelant.
    /// </summary>
    private static string? ExtractScheme(string value)
    {
        var colon = value.IndexOf(':');
        if (colon <= 0)
            return null;

        for (var i = 0; i < colon; i++)
        {
            var c = value[i];
            var valid = i == 0
                ? char.IsAsciiLetter(c)
                : char.IsAsciiLetterOrDigit(c) || c is '+' or '-' or '.';
            if (!valid)
                return null;
        }

        return value[..colon].ToLowerInvariant();
    }

    private static bool ContainsControlCharacters(string value)
    {
        foreach (var c in value)
        {
            if (char.IsControl(c))
                return true;
        }
        return false;
    }
}

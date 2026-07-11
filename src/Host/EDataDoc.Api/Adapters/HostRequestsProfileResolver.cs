using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// Résout l'<see cref="AccessProfile"/> COURANT d'une requête HTTP à partir de l'identité SIMULÉE
/// (US-001 : connexion par sélection de profil, pas d'IdP réel au MVP — G0 q3). Le front transmet le
/// code du profil choisi dans un cookie de commodité <c>x-sim-profile</c> (NON httpOnly, cf.
/// <c>ProfileContext.tsx</c>).
///
/// IMPORTANT (sécurité) : ce résolveur ne fait qu'AMORCER une identité revendiquée. TOUTES les décisions
/// d'autorisation restent CÔTÉ SERVEUR (matrice BC-08 + cloisonnement Department), appliquées par les
/// services applicatifs BC-03 sur le profil résolu ici. Un cookie forgé ne confère donc AUCUN droit
/// au-delà de ce que la garde serveur accorde au rôle correspondant. Le référentiel des profils
/// (<see cref="IAccessProfileStore"/>) est la source de vérité.
///
/// AC3 négatif (US-001, R-AUDIT-08) — CHEMIN SÛR : un code EXPLICITEMENT fourni mais inconnu/malformé ne
/// retombe PLUS silencieusement sur un profil par défaut. La garde HTTP
/// <see cref="SimulatedProfileValidationMiddleware"/> — qui appelle <see cref="IsExplicitlyInvalid"/> —
/// REFUSE (403 neutre) et JOURNALISE la tentative AVANT tout endpoint. Le comportement légitime est
/// préservé : cookie ABSENT (session initiale) → défaut borné P03 ; codes valides P01..P07 → résolus.
///
/// Ce seam N'EST enregistré et n'a de sens qu'en environnement NonProduction (barrière A-SIM, ADR-012 §4).
/// </summary>
internal static class HostRequestsProfileResolver
{
    /// <summary>Nom du cookie de commodité portant le code du profil simulé (aligné sur le front).</summary>
    public const string CookieName = "x-sim-profile";

    /// <summary>Profil par défaut si le cookie est absent ou inconnu : DSG/Advisor (P03), aligné sur le persona affiché par défaut côté front.</summary>
    private const string DefaultProfileId = "P03";

    /// <summary>
    /// Résout le profil courant. Retombe TOUJOURS sur un profil connu et borné (jamais null), pour que
    /// l'application soit fonctionnelle dès le premier chargement en démo NonProduction.
    /// </summary>
    public static AccessProfile Resolve(HttpContext context, IAccessProfileStore profiles)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(profiles);

        var claimed = context.Request.Cookies.TryGetValue(CookieName, out var value) ? value : null;
        var profileId = MapToProfileId(claimed);

        if (profiles.TryGet(profileId, out var profile))
            return profile;

        // Sécurité en profondeur : si le référentiel ne connaît pas le code mappé, retomber sur le défaut.
        return profiles.TryGet(DefaultProfileId, out var fallback)
            ? fallback
            : throw new InvalidOperationException(
                $"Aucun profil simulé par défaut ('{DefaultProfileId}') n'est amorcé dans le référentiel BC-08.");
    }

    /// <summary>
    /// Traduit un code de persona front (P01..P07) en identifiant de profil amorcé par BC-08. Le persona
    /// « Contributeur Department » (P04) est cloisonné : on le rattache à un profil Department concret
    /// (P04-FIN par défaut). Tout code inconnu/vide retombe sur le profil par défaut.
    /// </summary>
    private static string MapToProfileId(string? claimed)
    {
        if (string.IsNullOrWhiteSpace(claimed))
            return DefaultProfileId;

        var code = claimed.Trim();

        // Le contributeur Department simulé (P04) est rattaché à une Direction concrète (cloisonnement R-INP-06).
        if (string.Equals(code, "P04", StringComparison.OrdinalIgnoreCase))
            return "P04-FIN";

        return code;
    }

    /// <summary>
    /// Vrai SSI un code de profil a été EXPLICITEMENT fourni (cookie <c>x-sim-profile</c> non vide) mais ne
    /// correspond à AUCUN profil connu du référentiel BC-08 après mapping (US-001 AC3, R-AUDIT-08). Un cookie
    /// ABSENT (session initiale) N'EST JAMAIS « invalide » : il retombe légitimement sur le défaut borné P03.
    /// Sert à la garde de refus <see cref="SimulatedProfileValidationMiddleware"/> : seul un code fourni mais
    /// invalide est refusé/journalisé — jamais l'élargissement silencieux d'un code inconnu vers un défaut.
    /// </summary>
    public static bool IsExplicitlyInvalid(HttpContext context, IAccessProfileStore profiles, out string claimedCode)
    {
        ArgumentNullException.ThrowIfNull(context);
        var claimed = context.Request.Cookies.TryGetValue(CookieName, out var value) ? value : null;
        return IsClaimedProfileInvalid(claimed, profiles, out claimedCode);
    }

    /// <summary>
    /// Cœur PUR (sans HttpContext, testable en isolation) de la règle AC3 : décide si un code de profil
    /// revendiqué est explicitement invalide. Un code <c>null</c>/vide (session initiale) → jamais invalide.
    /// </summary>
    public static bool IsClaimedProfileInvalid(string? claimedCookieValue, IAccessProfileStore profiles, out string claimedCode)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        claimedCode = string.Empty;
        if (string.IsNullOrWhiteSpace(claimedCookieValue))
            return false; // Session initiale : aucun code fourni, défaut légitime (pas un refus).

        claimedCode = claimedCookieValue.Trim();
        var profileId = MapToProfileId(claimedCookieValue);
        return !profiles.TryGet(profileId, out _);
    }
}

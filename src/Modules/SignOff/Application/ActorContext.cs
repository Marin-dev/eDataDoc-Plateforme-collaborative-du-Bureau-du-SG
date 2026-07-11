namespace EDataDoc.Modules.SignOff.Application;

/// <summary>
/// Identité de l'acteur **résolue côté serveur** à partir du contexte d'exécution authentifié
/// (au MVP : connexion simulée par profil — la garde d'accès reste réelle, US-001/US-003).
///
/// Jamais construit à partir d'un champ arbitraire du client : <see cref="ProfileId"/> et
/// <see cref="RoleCode"/> proviennent de la session serveur (SEC-REQ-17 / AB-09). Cette valeur
/// alimente la non-répudiation des décisions (qui) et la trace d'audit.
/// </summary>
public sealed record ActorContext
{
    /// <summary>Identifiant technique stable (ProfileId / principal), non vide.</summary>
    public string ProfileId { get; }

    /// <summary>Code de rôle canonique (« P02 », « P03 », « P07 »…), non vide.</summary>
    public string RoleCode { get; }

    /// <summary>Libellé d'affichage non sensible (ex. « Bureau du SG »). Optionnel.</summary>
    public string? DisplayName { get; }

    private ActorContext(string profileId, string roleCode, string? displayName)
    {
        ProfileId = profileId;
        RoleCode = roleCode;
        DisplayName = displayName;
    }

    public static ActorContext FromTrustedSession(string profileId, string roleCode, string? displayName = null)
    {
        if (string.IsNullOrWhiteSpace(profileId))
            throw new ArgumentException("ProfileId (serveur) obligatoire.", nameof(profileId));
        if (string.IsNullOrWhiteSpace(roleCode))
            throw new ArgumentException("RoleCode obligatoire.", nameof(roleCode));

        return new ActorContext(profileId.Trim(), roleCode.Trim(),
            string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim());
    }
}

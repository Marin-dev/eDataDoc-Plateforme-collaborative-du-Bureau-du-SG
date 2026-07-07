namespace Edatadoc.Access.Domain;

/// <summary>
/// Aggregate Root `AccessProfile` (domain-model.md §BC-08).
/// Invariant (US-001) : un AccessProfile porte TOUJOURS un <see cref="Role"/> ET un
/// <see cref="PermissionScope"/> non vide. La sélection d'un profil au MVP = « connexion simulée »,
/// mais ne confère AUCUN droit au-delà de ce que la garde serveur autorise (US-003).
/// </summary>
public sealed class AccessProfile
{
    /// <summary>Identifiant stable du profil (ex. "P04-FIN"). Validé côté serveur contre les profils connus.</summary>
    public string ProfileId { get; }

    public Role Role { get; }

    public PermissionScope Scope { get; }

    public AccessProfile(string profileId, Role role, PermissionScope scope)
    {
        if (string.IsNullOrWhiteSpace(profileId))
            throw new ArgumentException("ProfileId requis.", nameof(profileId));
        ArgumentNullException.ThrowIfNull(scope);
        if (scope.IsEmpty)
            throw new ArgumentException(
                "Un AccessProfile porte toujours un PermissionScope non vide (invariant US-001 / R-ACC-06).",
                nameof(scope));

        ProfileId = profileId.Trim();
        Role = role;
        Scope = scope;
    }

    public override string ToString() => $"{ProfileId} ({Role})";
}

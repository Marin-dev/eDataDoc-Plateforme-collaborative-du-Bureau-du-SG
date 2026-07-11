namespace EDataDoc.Modules.Audit.Domain;

/// <summary>
/// Référence (Value Object) à l'acteur d'un événement, telle que **résolue par le serveur**.
///
/// SEC-REQ-17 / AB-09 : l'identité de l'acteur est déterminée par une source serveur de
/// confiance (contexte d'exécution authentifié), jamais par une valeur arbitraire fournie
/// par le client. Cette classe ne porte que des **métadonnées non sensibles** (identifiant
/// technique + rôle + libellé d'affichage), pas de secret ni de contenu documentaire (SEC-REQ-18).
/// </summary>
public sealed record ActorRef
{
    /// <summary>Identifiant technique stable de l'acteur (ProfileId / principal), non nul.</summary>
    public string ActorId { get; }

    /// <summary>Rôle (P01..P07) au moment de l'action, pour la traçabilité qui-a-fait-quoi.</summary>
    public string Role { get; }

    /// <summary>Libellé d'affichage non sensible (ex. « Bureau du SG »). Optionnel.</summary>
    public string? DisplayName { get; }

    private ActorRef(string actorId, string role, string? displayName)
    {
        ActorId = actorId;
        Role = role;
        DisplayName = displayName;
    }

    /// <summary>
    /// Fabrique l'acteur à partir de valeurs **résolues côté serveur**. À n'appeler qu'avec
    /// l'identité issue du contexte d'exécution de confiance (jamais d'un champ client).
    /// </summary>
    public static ActorRef FromTrustedContext(string actorId, string role, string? displayName = null)
    {
        if (string.IsNullOrWhiteSpace(actorId))
            throw new AuditValidationException("L'identifiant de l'acteur (serveur) est obligatoire.");
        if (string.IsNullOrWhiteSpace(role))
            throw new AuditValidationException("Le rôle de l'acteur est obligatoire.");

        return new ActorRef(actorId.Trim(), role.Trim(), string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim());
    }

    /// <summary>Reconstruction depuis la persistance (relecture du journal).</summary>
    public static ActorRef Rehydrate(string actorId, string role, string? displayName) =>
        new(actorId, role, displayName);
}

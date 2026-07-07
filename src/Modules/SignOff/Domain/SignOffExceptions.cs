namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>Entrée invalide à la frontière du domaine Sign-off (validation des entrées, US-050/051).</summary>
public sealed class SignOffValidationException : Exception
{
    public SignOffValidationException(string message) : base(message) { }
}

/// <summary>
/// Transition interdite par la machine à états du Sign-off (ex. décider hors de <c>InReview</c>).
/// Protège les invariants R-SGN-01/02/03 côté **domaine**, indépendamment de l'UI.
/// </summary>
public sealed class SignOffStateException : Exception
{
    public SignOffStateException(string message) : base(message) { }
}

/// <summary>
/// Tentative non autorisée (rôle non habilité à demander / décider / configurer / transmettre).
/// La garde d'accès reste **serveur** (SEC-REQ-05) : levée avant tout effet, la tentative est journalisée.
/// </summary>
public sealed class SignOffAuthorizationException : Exception
{
    public SignOffAuthorizationException(string message) : base(message) { }
}

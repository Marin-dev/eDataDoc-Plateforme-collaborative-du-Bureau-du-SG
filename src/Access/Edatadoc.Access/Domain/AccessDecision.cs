namespace Edatadoc.Access.Domain;

/// <summary>
/// Motif de refus — conservé CÔTÉ SERVEUR pour l'audit uniquement.
/// Il ne doit JAMAIS être renvoyé au client : la couche HTTP mappe tout refus vers un 403 neutre,
/// sans révéler l'existence de la ressource ni le motif (US-003 / US-038 non-divulgation).
/// </summary>
public enum DenialReason
{
    None,
    NotPermittedByMatrix,       // refus par défaut (matrice role × action) — SEC-REQ-05
    OutOfDepartmentScope,       // cloisonnement Department / ressource hors portée / absente — R-ACC-03, R-INP-06
    ConfidentialityNotEntitled, // contenu C3 non habilité — SEC-REQ-07
    SimulatedModeBlocked,       // mode simulé bloqué (production / fail-closed) — SEC-REQ-02
    UnknownProfile              // profil inconnu ou malformé — US-001
}

/// <summary>
/// Décision d'accès de la garde serveur. Refus par défaut : toute action non explicitement permise est refusée.
/// </summary>
public sealed record AccessDecision(bool IsPermitted, DenialReason Reason)
{
    public static readonly AccessDecision Permit = new(true, DenialReason.None);

    /// <summary>Refus neutre. Le motif reste interne (audit) ; le client ne voit qu'un 403 sans fuite.</summary>
    public static AccessDecision Deny(DenialReason reason) => new(false, reason);

    public bool IsDenied => !IsPermitted;
}

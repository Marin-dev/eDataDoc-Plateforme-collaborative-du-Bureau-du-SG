using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Application;

/// <summary>Résultat d'une tentative de sélection de profil (connexion simulée — US-001).</summary>
public sealed record LoginResult(
    bool Success,
    AccessProfile? Profile,
    string? DomainEvent,
    DenialReason Reason,
    string Message);

/// <summary>
/// Service de « connexion simulée par sélection de profil » (US-001).
/// Le mode simulé est un mécanisme d'AMORÇAGE, pas d'autorisation : il fournit une identité/rôle
/// revendiqué, valide contre les profils connus, et émet <c>AccessProfileSelected</c>. Il ne peut ni
/// contourner la garde serveur (US-003) ni s'activer en production (garde-fou US-093 / SEC-REQ-02).
/// </summary>
public sealed class SimulatedLoginService
{
    private readonly IAccessProfileStore _store;
    private readonly SimulatedModeGuard _modeGuard;
    private readonly IAccessAuditSink _audit;
    private readonly IClock _clock;

    public SimulatedLoginService(
        IAccessProfileStore store,
        SimulatedModeGuard modeGuard,
        IAccessAuditSink audit,
        IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _modeGuard = modeGuard ?? throw new ArgumentNullException(nameof(modeGuard));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Sélectionne un profil simulé. Étapes : (1) garde-fou production (US-093), (2) validation de
    /// l'identifiant contre les profils connus (refus neutre si inconnu/malformé), (3) émission de
    /// l'événement <c>AccessProfileSelected</c> + audit (horodatage serveur).
    /// </summary>
    public LoginResult SelectProfile(string operatorId, string profileId)
    {
        // 1. Garde-fou production : le mode simulé ne peut pas s'activer en prod (US-001 abuse / SEC-REQ-02).
        var mode = _modeGuard.Evaluate(operatorId);
        if (!mode.Allowed)
            return new LoginResult(false, null, null, DenialReason.SimulatedModeBlocked, mode.Message);

        // 2. Validation de l'identifiant de profil (US-001 scénario négatif).
        if (string.IsNullOrWhiteSpace(profileId) || !_store.TryGet(profileId, out var profile))
        {
            _audit.Record(new AccessAuditEntry(
                _clock.UtcNow,
                string.IsNullOrWhiteSpace(profileId) ? "(null)" : profileId,
                "AccessProfileSelected",
                ResourceId: null,
                BoundedContext: "BC-08",
                Path: AccessPath.Api,
                Outcome: "Denied",
                ReasonCode: DenialReason.UnknownProfile.ToString()));

            return new LoginResult(false, null, null, DenialReason.UnknownProfile,
                "Profil inconnu ou malformé — sélection refusée. Aucun périmètre chargé.");
        }

        // 3. Émission de l'événement de domaine + audit (horodatage serveur).
        _audit.Record(new AccessAuditEntry(
            _clock.UtcNow,
            profile.ProfileId,
            "AccessProfileSelected",
            ResourceId: null,
            BoundedContext: "BC-08",
            Path: AccessPath.Api,
            Outcome: "Permitted",
            ReasonCode: profile.Role.ToString()));

        return new LoginResult(true, profile, "AccessProfileSelected", DenialReason.None,
            $"Profil {profile.ProfileId} sélectionné. Périmètre rechargé selon le PermissionScope.");
    }
}

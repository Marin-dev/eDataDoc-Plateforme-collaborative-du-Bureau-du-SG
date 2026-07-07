using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Application;

/// <summary>
/// Garde d'accès serveur — SEULE source de vérité d'accès (US-003, US-038).
/// Refus par défaut ; s'applique de manière UNIFORME à chaque frontière de BC, quelle que soit la
/// voie d'accès (identifiant direct, recherche, notification, API). L'auth simulée (US-001) n'affaiblit
/// jamais cette garde : elle ne fournit qu'un rôle revendiqué.
///
/// Ordre d'évaluation :
///   1. Matrice role × action (refus par défaut) — SEC-REQ-05.
///   2. Ressource absente → refus NEUTRE (non-divulgation, US-038 : « n'existe pas » ≡ « existe mais interdit »).
///   3. Cloisonnement Department (portée du profil) — R-ACC-03 / R-INP-06 (anti-IDOR).
///   4. Confidentialité C3 → habilitation explicite requise (ACL, US-091) — SEC-REQ-07.
/// </summary>
public sealed class AccessGuard
{
    private readonly AuthorizationMatrix _matrix;
    private readonly IConfidentialityPolicyStore _confidentiality;
    private readonly IAccessAuditSink _audit;
    private readonly IClock _clock;

    public AccessGuard(
        AuthorizationMatrix matrix,
        IConfidentialityPolicyStore confidentiality,
        IAccessAuditSink audit,
        IClock clock)
    {
        _matrix = matrix ?? throw new ArgumentNullException(nameof(matrix));
        _confidentiality = confidentiality ?? throw new ArgumentNullException(nameof(confidentiality));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Autorise (ou refuse) une action à une frontière de BC. Journalise toute tentative refusée
    /// (qui, quand, ressource visée, voie d'accès — US-038). <paramref name="resource"/> peut être null :
    /// dans ce cas, une action « globale » est évaluée sur la seule matrice, sinon refus neutre.
    /// </summary>
    public AccessDecision Authorize(
        AccessProfile profile,
        AccessAction action,
        ResourceDescriptor? resource,
        AccessPath path = AccessPath.Api)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var decision = Evaluate(profile, action, resource);
        if (decision.IsDenied)
            AuditDenied(profile, action, resource, path, decision.Reason);

        return decision;
    }

    /// <summary>
    /// Filtre une collection selon les droits de lecture (recherche — US-038, R-SRC-02).
    /// N'expose AUCUNE ressource hors périmètre ; ne journalise pas chaque élément filtré (évite le bruit
    /// et respecte la non-divulgation : « rien n'indique que la ressource existe »).
    /// </summary>
    public IReadOnlyList<T> FilterReadable<T>(
        AccessProfile profile,
        AccessAction action,
        IEnumerable<T> items,
        Func<T, ResourceDescriptor> describe)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(describe);

        var result = new List<T>();
        foreach (var item in items)
        {
            if (Evaluate(profile, action, describe(item)).IsPermitted)
                result.Add(item);
        }
        return result;
    }

    // --- Évaluation pure (sans effet de bord) : réutilisée par Authorize et FilterReadable. ---
    private AccessDecision Evaluate(AccessProfile profile, AccessAction action, ResourceDescriptor? resource)
    {
        // 1. Refus par défaut sur la matrice role × action.
        if (!_matrix.IsPermitted(profile.Role, action))
            return AccessDecision.Deny(DenialReason.NotPermittedByMatrix);

        // 2. Ressource absente : les actions globales n'exigent pas de ressource ; sinon refus neutre
        //    (non-divulgation — indistinguable de « existe mais interdit »).
        if (resource is null)
        {
            return AccessActions.IsGlobal(action)
                ? AccessDecision.Permit
                : AccessDecision.Deny(DenialReason.OutOfDepartmentScope);
        }

        // 3. Cloisonnement Department (R-ACC-03 / R-INP-06) : la ressource cloisonnée doit être dans la portée.
        if (resource.OwnerDepartment is not null && !profile.Scope.Covers(resource.OwnerDepartment))
            return AccessDecision.Deny(DenialReason.OutOfDepartmentScope);

        // 4. Confidentialité C3 (SEC-REQ-07) : habilitation explicite requise (ACL — US-091).
        if (resource.Confidentiality == ConfidentialityLevel.HighlyConfidential)
        {
            var department = resource.OwnerDepartment ?? Department.Of("_global");
            if (!_confidentiality.IsEntitled(profile.Role, department, ConfidentialityLevel.HighlyConfidential))
                return AccessDecision.Deny(DenialReason.ConfidentialityNotEntitled);
        }

        return AccessDecision.Permit;
    }

    private void AuditDenied(
        AccessProfile profile,
        AccessAction action,
        ResourceDescriptor? resource,
        AccessPath path,
        DenialReason reason)
    {
        _audit.Record(new AccessAuditEntry(
            TimestampUtc: _clock.UtcNow,
            ProfileId: profile.ProfileId,
            ActionOrEvent: action.ToString(),
            ResourceId: resource?.ResourceId,
            BoundedContext: resource?.BoundedContext,
            Path: path,
            Outcome: "Denied",
            ReasonCode: reason.ToString()));
    }
}

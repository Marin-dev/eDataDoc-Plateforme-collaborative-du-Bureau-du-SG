using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Application;

/// <summary>Résultat de l'évaluation du garde-fou du mode simulé (US-093).</summary>
public sealed record SimulatedModeEvaluation(bool Allowed, string Message)
{
    /// <summary>Vrai si l'évaluation a échoué faute d'information fiable sur l'environnement (fail-closed).</summary>
    public bool EnvironmentUnavailable { get; init; }
}

/// <summary>
/// Garde-fou empêchant l'activation du mode « connexion simulée » en PRODUCTION (US-093 / SEC-REQ-02).
/// Comportement FAIL-CLOSED : en cas de doute (Production, environnement indéterminé, service indisponible),
/// le mode simulé reste désactivé. Toute tentative — autorisée ou bloquée — est journalisée.
/// </summary>
public sealed class SimulatedModeGuard
{
    private const string EventName = "ActivateSimulatedMode";

    private readonly ISystemEnvironment _environment;
    private readonly IAccessAuditSink _audit;
    private readonly IClock _clock;

    public SimulatedModeGuard(ISystemEnvironment environment, IAccessAuditSink audit, IClock clock)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Le mode simulé peut-il être activé pour cet opérateur ? Fail-closed par défaut.
    /// </summary>
    public SimulatedModeEvaluation Evaluate(string operatorId)
    {
        EnvironmentKind kind;
        try
        {
            kind = _environment.Resolve();
        }
        catch (Exception)
        {
            // Service de configuration indisponible → refus par défaut (US-093, état Erreur).
            Audit(operatorId, "Blocked", "EnvironmentUnavailable");
            return new SimulatedModeEvaluation(
                Allowed: false,
                Message: "Environnement indéterminé (service de configuration indisponible) — mode simulé refusé (fail-closed).")
            {
                EnvironmentUnavailable = true
            };
        }

        switch (kind)
        {
            case EnvironmentKind.NonProduction:
                Audit(operatorId, "Permitted", kind.ToString());
                return new SimulatedModeEvaluation(true, "Mode simulé autorisé (environnement non-production).");

            case EnvironmentKind.Production:
                Audit(operatorId, "Blocked", kind.ToString());
                return new SimulatedModeEvaluation(false, "Mode simulé interdit en production (SEC-REQ-02).");

            default: // Unknown → fail-closed
                Audit(operatorId, "Blocked", EnvironmentKind.Unknown.ToString());
                return new SimulatedModeEvaluation(false, "Environnement indéterminé — refus par défaut (fail-closed).")
                {
                    EnvironmentUnavailable = true
                };
        }
    }

    private void Audit(string operatorId, string outcome, string environmentTarget)
    {
        _audit.Record(new AccessAuditEntry(
            TimestampUtc: _clock.UtcNow,
            ProfileId: string.IsNullOrWhiteSpace(operatorId) ? "(unknown-operator)" : operatorId,
            ActionOrEvent: EventName,
            ResourceId: null,
            BoundedContext: "BC-08",
            Path: AccessPath.Api,
            Outcome: outcome,
            ReasonCode: environmentTarget));
    }
}

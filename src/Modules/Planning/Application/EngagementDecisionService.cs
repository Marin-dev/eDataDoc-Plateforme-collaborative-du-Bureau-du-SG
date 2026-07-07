using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>Action de décision demandée (ensemble fermé — US-012).</summary>
public enum DecisionAction
{
    Approve,
    Decline
}

/// <summary>
/// Commande de décision d'engagement (US-012). L'auteur et l'horodatage NE sont PAS pris du client :
/// l'auteur vient de l'<see cref="AccessProfile"/> serveur, l'horodatage de l'horloge serveur (SEC-REQ-17).
/// </summary>
public sealed record RecordEngagementDecisionCommand
{
    public required string EngagementId { get; init; }
    public required DecisionAction Action { get; init; }
    public string? Rationale { get; init; }
}

/// <summary>
/// Service applicatif US-012 : trace une décision d'engagement (Approve/Decline).
/// Garde SERVEUR P02 (SEC-REQ-05) ; toute tentative non habilitée est refusée ET journalisée comme
/// événement de sécurité, l'état restant Pending. Horodatage serveur (SEC-REQ-17), justification
/// obligatoire au refus, immutabilité (aucune réécriture d'une décision terminale). R-ENG-04 :
/// l'approbation autorise le provisioning du workspace en aval.
/// </summary>
public sealed class EngagementDecisionService
{
    private readonly IEngagementStore _store;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;

    public EngagementDecisionService(IEngagementStore store, IPlanningAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public PlanningResult<EngagementDecision> Decide(AccessProfile actor, RecordEngagementDecisionCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Garde décideur habilité (P02). Abuse case : refus serveur + événement de SÉCURITÉ journalisé.
        if (!EngagementCommandPolicy.CanDecideEngagement(actor.Role))
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "EngagementDecisionAttempt", command.EngagementId, "Denied",
                "SecurityEvent:UnauthorizedDecision"));
            return PlanningResult<EngagementDecision>.Forbidden();
        }

        // 2. Chargement (clone copy-on-read : une mutation locale non persistée sera abandonnée).
        EngagementId id;
        try { id = EngagementId.Of(command.EngagementId); }
        catch (PlanningValidationException ex) { return PlanningResult<EngagementDecision>.Invalid(ex.Field, ex.Message); }

        if (!_store.TryGet(id, out var engagement))
            return PlanningResult<EngagementDecision>.NotFound();

        // 3. Construction du VO décision (horodatage SERVEUR, justification neutralisée/obligatoire au refus).
        EngagementDecision decision;
        try
        {
            var status = command.Action == DecisionAction.Approve ? DecisionStatus.Approved : DecisionStatus.Declined;
            decision = EngagementDecision.Record(status, actor.ProfileId, _clock.UtcNow, command.Rationale);
            engagement.RecordDecision(decision); // transition depuis Pending uniquement (immutabilité)
        }
        catch (PlanningValidationException ex)
        {
            return PlanningResult<EngagementDecision>.Invalid(ex.Field, ex.Message);
        }

        // 4. Persistance. Si indisponible : rien n'est committé, l'état de l'engagement reste Pending.
        try
        {
            _store.Save(engagement);
        }
        catch (EngagementStoreUnavailableException)
        {
            return PlanningResult<EngagementDecision>.Unavailable();
        }

        // 5. Journalisation inaltérable de la décision (qui, quand, quoi, motif) — SEC-REQ-15, R-AUD-01.
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, "EngagementDecisionRecorded", engagement.Id.Value, "Recorded",
            Detail: decision.Status.ToString()));

        return PlanningResult<EngagementDecision>.Ok(decision);
    }
}

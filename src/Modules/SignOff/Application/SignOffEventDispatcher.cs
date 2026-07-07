using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>
/// Traduit les événements de domaine du Sign-off en écritures **append-only** au journal d'audit
/// (BC-10, US-053) et en **notifications de plateforme** (BC-09) — via les ports transverses, sans
/// réécrire ces contrats.
///
/// Garanties portées ici :
/// <list type="bullet">
///   <item>Horodatage **serveur** propagé à l'audit (SEC-REQ-17) : celui de la décision pour les
///     verdicts, celui de l'horloge serveur pour la demande — jamais une valeur client (AB-09).</item>
///   <item>Clés d'idempotence déterministes ⇒ exactly-once au rejeu (outbox).</item>
///   <item>R-NOT-01 : notifications sans donnée sensible superflue (références + type d'événement).</item>
/// </list>
/// </summary>
internal sealed class SignOffEventDispatcher
{
    private readonly ISignOffAuditSink _audit;
    private readonly ISignOffNotificationPort _notifications;
    private readonly IServerClock _clock;

    public SignOffEventDispatcher(ISignOffAuditSink audit, ISignOffNotificationPort notifications, IServerClock clock)
    {
        _audit = audit;
        _notifications = notifications;
        _clock = clock;
    }

    public async Task DispatchAsync(
        string signOffId,
        IReadOnlyList<ISignOffDomainEvent> events,
        ActorContext actor,
        SignOffConfidentiality confidentiality,
        string? requesterProfileIdForNotifications,
        CancellationToken cancellationToken)
    {
        foreach (var evt in events)
        {
            switch (evt)
            {
                case ApprovalRequested requested:
                    await _audit.RecordAsync(new SignOffAuditRecord
                    {
                        IdempotencyKey = $"signoff-{signOffId}-requested",
                        EventCode = SignOffEventCodes.ApprovalRequested,
                        ActorId = requested.RequestedByProfileId,
                        ActorRole = actor.RoleCode,
                        Target = requested.Target,
                        OccurredAt = _clock.UtcNow, // horodatage serveur de la demande (SEC-REQ-17)
                        Summary = "Demande d'approbation",
                    }, cancellationToken);
                    break;

                case ApprovalGranted granted:
                    await AuditDecisionAsync(signOffId, SignOffEventCodes.ApprovalGranted, granted.Decision, granted.Target, cancellationToken);
                    await _notifications.NotifyAsync(DecisionNotification(
                        signOffId, SignOffEventCodes.ApprovalGranted, granted.Decision, granted.Target, confidentiality, recipient: null), cancellationToken);
                    break;

                case ChangesRequested changes:
                    await AuditDecisionAsync(signOffId, SignOffEventCodes.ChangesRequested, changes.Decision, changes.Target, cancellationToken);
                    // Renvoi : notifier explicitement le demandeur (P03) avec le motif.
                    await _notifications.NotifyAsync(DecisionNotification(
                        signOffId, SignOffEventCodes.ChangesRequested, changes.Decision, changes.Target, confidentiality, recipient: requesterProfileIdForNotifications), cancellationToken);
                    break;

                case ApprovalRejected rejected:
                    await AuditDecisionAsync(signOffId, SignOffEventCodes.ApprovalRejected, rejected.Decision, rejected.Target, cancellationToken);
                    await _notifications.NotifyAsync(DecisionNotification(
                        signOffId, SignOffEventCodes.ApprovalRejected, rejected.Decision, rejected.Target, confidentiality, recipient: requesterProfileIdForNotifications), cancellationToken);
                    break;

                case PackageReadyForTransmission:
                    // Signal transverse consommé par BC-02 (déblocage transmission) : pas d'entrée
                    // d'audit distincte ici (l'approbation finale est déjà tracée via ApprovalGranted).
                    break;
            }
        }
    }

    private Task AuditDecisionAsync(string signOffId, string eventCode, ApprovalDecision decision, SignOffTarget target, CancellationToken ct) =>
        _audit.RecordAsync(new SignOffAuditRecord
        {
            IdempotencyKey = $"signoff-{signOffId}-step{decision.StepIndex}-{eventCode}-{decision.TargetVersion}",
            EventCode = eventCode,
            ActorId = decision.ApproverId,
            ActorRole = decision.ApproverRole,
            Target = target,
            OccurredAt = decision.DecidedAt, // horodatage serveur de la décision (SEC-REQ-17)
            Summary = SummaryFor(eventCode, decision),
        }, ct);

    private static SignOffNotification DecisionNotification(
        string signOffId, string typeCode, ApprovalDecision decision, SignOffTarget target,
        SignOffConfidentiality confidentiality, string? recipient) =>
        new()
        {
            IdempotencyKey = $"signoff-{signOffId}-step{decision.StepIndex}-{typeCode}-{decision.TargetVersion}-notif",
            TypeCode = typeCode,
            Target = target,
            RecipientProfileId = recipient,
            Confidentiality = confidentiality,
        };

    // Le motif (métadonnée bornée) accompagne la trace des renvois/rejets ; jamais de contenu documentaire.
    private static string? SummaryFor(string eventCode, ApprovalDecision decision) => eventCode switch
    {
        SignOffEventCodes.ChangesRequested => $"Changements demandés : {decision.Comment}",
        SignOffEventCodes.ApprovalRejected => $"Rejet : {decision.Comment}",
        _ => null,
    };
}

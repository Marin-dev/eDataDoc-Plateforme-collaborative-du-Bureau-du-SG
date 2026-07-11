using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>Résultat de la garde de transmission (US-052) : autorisée ou bloquée avec un motif clair.</summary>
public sealed record TransmissionCheck
{
    public required bool Allowed { get; init; }

    /// <summary>Code de motif de blocage (pour message UI + trace) ; null si autorisé.</summary>
    public string? ReasonCode { get; init; }

    public static TransmissionCheck Allow() => new() { Allowed = true };
    public static TransmissionCheck Block(string reasonCode) => new() { Allowed = false, ReasonCode = reasonCode };

    // Codes de motif exposables (neutres, sans fuite).
    public const string NoApprovedSignOff = "NoApprovedSignOff";       // aucun sign-off approuvé (R-MIS-02)
    public const string VersionNotApproved = "VersionNotApproved";     // version courante ≠ version approuvée (R-SGN-01)
    public const string NotAuthorized = "NotAuthorized";               // acteur non habilité à transmettre
}

/// <summary>
/// Service applicatif — <b>US-052 : Bloquer la transmission sans Sign-off approuvé</b>.
/// Point d'<b>intégration BC-02</b> : le MissionWorkspace (BC-02) APPELLE cette garde avant de faire
/// passer un Mission Package à <c>Delivered</c> (R-MIS-02). BC-05 est l'autorité du Sign-off ; il
/// expose la vérification, BC-02 en dépend — aucun des deux ne réécrit le code de l'autre.
///
/// Garde permanente (domaine + UI) — SEC-REQ-16 / AB-03 :
/// <list type="bullet">
///   <item>R-SGN-01 : exige un Sign-off <c>Approved</c> sur la <b>version exacte</b> transmise.</item>
///   <item>Piège classique (v1 approuvée, v2 courante) : la transmission de v2 est bloquée.</item>
///   <item>R-SGN-03 / US-054 : une approbation antérieure n'est jamais reportée sur une autre version.</item>
/// </list>
/// Toute tentative (autorisée ou bloquée) est journalisée en append-only.
/// </summary>
public sealed class SignOffTransmissionGuard
{
    private readonly ISignOffRepository _repository;
    private readonly ISignOffAuthorization _authorization;
    private readonly ISignOffAuditSink _audit;
    private readonly IServerClock _clock;

    public SignOffTransmissionGuard(
        ISignOffRepository repository,
        ISignOffAuthorization authorization,
        ISignOffAuditSink audit,
        IServerClock clock)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Vérifie si la transmission au SG de la <paramref name="requestedTarget"/> (version exacte) est
    /// permise. N'effectue aucune transition : renvoie un verdict que BC-02 applique. Journalise la tentative.
    /// </summary>
    public async Task<TransmissionCheck> CheckAsync(ActorContext actor, SignOffTarget requestedTarget, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(requestedTarget);

        // Autorisation d'abord : la garde s'ajoute à l'autorisation (US-052).
        if (!_authorization.CanTransmit(actor, requestedTarget))
        {
            var deniedCheck = TransmissionCheck.Block(TransmissionCheck.NotAuthorized);
            await AuditAttemptAsync(actor, requestedTarget, deniedCheck, cancellationToken);
            return deniedCheck;
        }

        var candidates = await _repository.FindByTargetAsync(requestedTarget.Kind, requestedTarget.TargetId, cancellationToken);

        var hasAnyApproved = candidates.Any(s => s.State == SignOffState.Approved);
        var approvesExact = candidates.Any(s => s.ApprovesExactVersion(requestedTarget));

        TransmissionCheck check;
        if (approvesExact)
            check = TransmissionCheck.Allow();                                   // R-SGN-01 satisfait sur la version exacte
        else if (hasAnyApproved)
            check = TransmissionCheck.Block(TransmissionCheck.VersionNotApproved); // v1 approuvée mais v2 courante (R-SGN-01)
        else
            check = TransmissionCheck.Block(TransmissionCheck.NoApprovedSignOff);  // aucun sign-off approuvé (R-MIS-02)

        await AuditAttemptAsync(actor, requestedTarget, check, cancellationToken);
        return check;
    }

    private Task AuditAttemptAsync(ActorContext actor, SignOffTarget target, TransmissionCheck check, CancellationToken ct) =>
        _audit.RecordAsync(new SignOffAuditRecord
        {
            IdempotencyKey = $"signoff-transmit-{target.Reference}-{actor.ProfileId}-{(check.Allowed ? "allowed" : check.ReasonCode)}-{_clock.UtcNow.Ticks}",
            EventCode = SignOffEventCodes.ApprovalGranted, // catégorie « transmission » rattachée à l'approbation (métadonnée)
            ActorId = actor.ProfileId,
            ActorRole = actor.RoleCode,
            Target = target,
            OccurredAt = _clock.UtcNow,
            Summary = check.Allowed ? "Transmission autorisée (version approuvée)" : $"Transmission bloquée : {check.ReasonCode}",
        }, ct);
}

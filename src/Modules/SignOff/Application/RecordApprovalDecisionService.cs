using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>Commande de décision d'approbation (US-051). Identité/horodatage résolus serveur, jamais client.</summary>
public sealed record RecordDecisionCommand
{
    public required ActorContext Actor { get; init; }
    public required string SignOffId { get; init; }
    public required ApprovalVerdict Verdict { get; init; }

    /// <summary>Motif ; obligatoire pour requestChanges/reject (validé par le domaine).</summary>
    public string? Comment { get; init; }

    /// <summary>
    /// Version attendue par le client (garde anti-conflit R-SGN-01/03) : la décision est refusée si
    /// elle ne correspond pas à la version figée courante du Sign-off (« cette version n'est plus la
    /// version soumise »). Optionnel : si null, aucune vérification de concordance client n'est faite.
    /// </summary>
    public string? ExpectedVersion { get; init; }
}

/// <summary>
/// Service applicatif — <b>US-051 : Approuver / demander des changements / rejeter</b>, avec trace
/// immuable (<b>US-053</b>) et respect de la règle « nouvelle version = nouveau Sign-off » (<b>US-054</b>).
///
/// Flux : chargement du Sign-off → garde d'accès serveur (rôle habilité à l'étape courante,
/// SEC-REQ-05) → garde anti-conflit de version (R-SGN-01/03) → décision **immuable** horodatée
/// serveur portée par l'aggregate (machine à états) → persistance → trace append-only + notification.
///
/// Multi-étapes (R-SGN-04) : l'<c>approve</c> d'une étape non finale ouvre l'étape suivante sans
/// émettre <c>PackageReadyForTransmission</c> ; seule la dernière étape rend le package transmissible.
/// </summary>
public sealed class RecordApprovalDecisionService
{
    private readonly ISignOffRepository _repository;
    private readonly ISignOffAuthorization _authorization;
    private readonly ISignOffAuditSink _audit;
    private readonly SignOffEventDispatcher _dispatcher;
    private readonly IServerClock _clock;

    public RecordApprovalDecisionService(
        ISignOffRepository repository,
        ISignOffAuthorization authorization,
        ISignOffAuditSink audit,
        ISignOffNotificationPort notifications,
        IServerClock clock)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _dispatcher = new SignOffEventDispatcher(audit, notifications, clock);
    }

    public async Task<SignOffView> DecideAsync(RecordDecisionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = command.Actor;

        var signOff = await _repository.GetAsync(command.SignOffId, cancellationToken)
                      ?? throw new SignOffValidationException($"Sign-off introuvable : {command.SignOffId}.");

        // Ouverture de la revue à la première décision (Requested -> InReview) ; les états terminaux
        // (Approved/ChangesRequested/Rejected) refusent toute décision (machine à états).
        if (signOff.State == SignOffState.Requested)
            signOff.StartReview();
        if (signOff.State != SignOffState.InReview)
            throw new SignOffStateException($"Décision impossible : le Sign-off n'est pas en revue (état {signOff.State}).");

        // Garde d'accès serveur : seul le rôle habilité à l'ÉTAPE COURANTE peut décider (SEC-REQ-05).
        // Vaut aussi bien pour l'abus « rôle non-approbateur tente d'approuver » que pour le multi-étapes.
        if (!_authorization.CanDecide(actor, signOff.Target, signOff.CurrentStep))
        {
            await AuditDeniedAsync(actor, signOff, cancellationToken);
            throw new SignOffAuthorizationException("Décision non autorisée pour ce rôle à l'étape courante.");
        }

        // Garde anti-conflit : la décision doit porter sur la version figée courante (R-SGN-01/03).
        if (command.ExpectedVersion is not null &&
            !string.Equals(command.ExpectedVersion.Trim(), signOff.Target.Version, StringComparison.Ordinal))
        {
            throw new SignOffValidationException("Cette version n'est plus la version soumise : décision refusée (conflit de version).");
        }

        // Décision immuable, horodatée serveur (AB-09) ; la machine à états applique le verdict.
        signOff.Decide(actor.ProfileId, actor.RoleCode, command.Verdict, command.Comment, _clock.UtcNow);

        await _repository.SaveAsync(signOff, cancellationToken);

        await _dispatcher.DispatchAsync(
            signOff.SignOffId, signOff.DequeueDomainEvents(), actor, signOff.Confidentiality,
            // Le demandeur est notifié en cas de renvoi/rejet ; au MVP on route vers l'audience de portée
            // via la mission (le destinataire nominatif du demandeur est résolu par BC-09 à l'intégration).
            requesterProfileIdForNotifications: null, cancellationToken);

        return SignOffView.From(signOff);
    }

    private Task AuditDeniedAsync(ActorContext actor, SignOffProcess signOff, CancellationToken ct) =>
        _audit.RecordAsync(new SignOffAuditRecord
        {
            IdempotencyKey = $"signoff-denied-decide-{signOff.SignOffId}-{actor.ProfileId}-{_clock.UtcNow.Ticks}",
            EventCode = SignOffEventCodes.ApprovalRejected,
            ActorId = actor.ProfileId,
            ActorRole = actor.RoleCode,
            Target = signOff.Target,
            OccurredAt = _clock.UtcNow,
            Summary = $"Tentative de décision refusée (étape {signOff.CurrentStepIndex})",
        }, ct);
}

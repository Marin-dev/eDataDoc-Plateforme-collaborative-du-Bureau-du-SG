using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>Commande de demande d'approbation (US-050). Contenu résolu serveur ; jamais d'identité client.</summary>
public sealed record RequestApprovalCommand
{
    public required ActorContext Actor { get; init; }
    public required SignOffTarget Target { get; init; }
    public required SignOffConfidentiality Confidentiality { get; init; }

    /// <summary>
    /// Clé de portée pour résoudre la profondeur configurée (US-092). Ex. « Speech », « Mission:HighLevel ».
    /// À défaut de configuration, le défaut mono-étape s'applique.
    /// </summary>
    public string? ScopeKey { get; init; }
}

/// <summary>
/// Service applicatif — <b>US-050 : Demander l'approbation d'une version</b>.
///
/// Flux : garde d'accès serveur (seul un P03 habilité sur la mission) → validation de la cible
/// (version existante et figeable, R-FIN-04 ; sinon refus — cas d'abus « version inexistante ») →
/// création d'un <see cref="SignOff"/> <c>Requested</c> avec la profondeur configurée (R-SGN-04) →
/// ouverture de la revue (<c>InReview</c>) → trace d'audit append-only + notification (via ports).
///
/// La règle <b>US-054</b> (nouvelle version ⇒ nouveau Sign-off) est structurelle : ce service crée
/// **toujours** un Sign-off distinct, lié à la cible versionnée exacte ; aucune approbation d'une
/// version antérieure n'est jamais reportée.
/// </summary>
public sealed class RequestApprovalService
{
    private readonly ISignOffRepository _repository;
    private readonly ISignOffConfigurationStore _configStore;
    private readonly ISignOffAuthorization _authorization;
    private readonly IFrozenVersionChecker _versionChecker;
    private readonly ISignOffAuditSink _audit;
    private readonly SignOffEventDispatcher _dispatcher;
    private readonly IServerClock _clock;

    public RequestApprovalService(
        ISignOffRepository repository,
        ISignOffConfigurationStore configStore,
        ISignOffAuthorization authorization,
        IFrozenVersionChecker versionChecker,
        ISignOffAuditSink audit,
        ISignOffNotificationPort notifications,
        IServerClock clock)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _configStore = configStore ?? throw new ArgumentNullException(nameof(configStore));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        _versionChecker = versionChecker ?? throw new ArgumentNullException(nameof(versionChecker));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _dispatcher = new SignOffEventDispatcher(audit, notifications, clock);
    }

    public async Task<SignOffView> RequestAsync(RequestApprovalCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = command.Actor;
        var target = command.Target;

        // 1. Garde d'accès serveur (SEC-REQ-05) : seul un demandeur habilité sur la mission (refus + journalisation).
        if (!_authorization.CanRequestApproval(actor, target))
        {
            await AuditDeniedAsync(actor, target, "request", cancellationToken);
            throw new SignOffAuthorizationException("Demande d'approbation non autorisée pour ce rôle/cette mission.");
        }

        // 2. Validation de la cible : version existante et figeable (R-FIN-04) — sinon refus (abuse case).
        if (!_versionChecker.IsFreezableExistingVersion(target))
        {
            await AuditDeniedAsync(actor, target, "request-invalid-version", cancellationToken);
            throw new SignOffValidationException("Cible de Sign-off invalide : version inexistante ou non figeable.");
        }

        // 3. Profondeur configurée (US-092) ; défaut mono-étape (« workflow le plus simple possible »).
        var scopeKey = string.IsNullOrWhiteSpace(command.ScopeKey) ? target.AuditTargetType : command.ScopeKey!;
        var config = await _configStore.GetAsync(scopeKey, cancellationToken)
                     ?? SignOffDepthConfiguration.DefaultSingleStep(scopeKey);

        // 4. Création du Sign-off au statut Requested, lié à la cible versionnée exacte (US-050).
        //    La revue (Requested -> InReview) s'ouvre à la première décision (US-051) — « workflow
        //    le plus simple possible » : aucune action manuelle d'ouverture de revue au MVP.
        var signOffId = BuildSignOffId(target);
        var signOff = SignOffProcess.Request(signOffId, target, command.Confidentiality, config.BuildSteps(), actor.ProfileId);

        await _repository.AddAsync(signOff, cancellationToken);

        // 5. Trace + notification (append-only / plateforme) via ports transverses.
        await _dispatcher.DispatchAsync(
            signOff.SignOffId, signOff.DequeueDomainEvents(), actor, signOff.Confidentiality,
            requesterProfileIdForNotifications: actor.ProfileId, cancellationToken);

        return SignOffView.From(signOff);
    }

    /// <summary>
    /// Identité stable du Sign-off, dérivée de la cible versionnée exacte : garantit qu'un Sign-off
    /// est unique par (kind, targetId, version) — support direct de R-SGN-03 (nouvelle version =
    /// nouvel identifiant = nouveau Sign-off).
    /// </summary>
    public static string BuildSignOffId(SignOffTarget target) =>
        $"signoff:{target.Kind}:{target.TargetId}@{target.Version}";

    private Task AuditDeniedAsync(ActorContext actor, SignOffTarget target, string action, CancellationToken ct) =>
        _audit.RecordAsync(new SignOffAuditRecord
        {
            IdempotencyKey = $"signoff-denied-{action}-{target.Reference}-{actor.ProfileId}-{_clock.UtcNow.Ticks}",
            EventCode = SignOffEventCodes.ApprovalRequested,
            ActorId = actor.ProfileId,
            ActorRole = actor.RoleCode,
            Target = target,
            OccurredAt = _clock.UtcNow,
            Summary = $"Tentative refusée : {action}",
        }, ct);
}

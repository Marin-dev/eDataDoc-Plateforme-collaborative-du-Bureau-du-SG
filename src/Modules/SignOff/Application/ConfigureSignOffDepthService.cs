using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>Preset de configuration disponible au MVP (US-092).</summary>
public enum SignOffDepthPreset
{
    /// <summary>Mono-étape par défaut : une seule approbation SGM (P02).</summary>
    SingleStepSgm,

    /// <summary>Deux étapes : DSG (P03) puis SGM (P02).</summary>
    DsgThenSgm
}

/// <summary>Commande de configuration de la profondeur du Sign-off (US-092). Réservée à l'Admin (P07).</summary>
public sealed record ConfigureDepthCommand
{
    public required ActorContext Actor { get; init; }
    public required string ScopeKey { get; init; }

    /// <summary>Preset appliqué, OU liste explicite de rôles approbateurs ordonnés (si <see cref="ApproverRolesInOrder"/> fourni).</summary>
    public SignOffDepthPreset? Preset { get; init; }

    /// <summary>Rôles approbateurs ordonnés (profondeur = nombre). Prioritaire sur <see cref="Preset"/> si fourni.</summary>
    public IReadOnlyList<string>? ApproverRolesInOrder { get; init; }
}

/// <summary>Résultat d'une configuration : avant/après pour la trace (US-092 : journaliser avant/après).</summary>
public sealed record DepthConfigurationResult
{
    public required string ScopeKey { get; init; }
    public required int PreviousDepth { get; init; }
    public required int NewDepth { get; init; }
    public required IReadOnlyList<string> Steps { get; init; }
}

/// <summary>
/// Service applicatif — <b>US-092 : Configurer la profondeur du workflow de Sign-off</b>.
///
/// Invariants (portés domaine + service) :
/// <list type="bullet">
///   <item>Seul un <b>Admin (P07)</b> configure la profondeur ; tout autre rôle est refusé et journalisé (SEC-REQ-05).</item>
///   <item>Profondeur validée côté serveur : entier <b>&gt;= 1</b> ; une config à 0 étape est **refusée**
///     et la configuration précédente (&gt;= 1) reste en vigueur.</item>
///   <item>Défaut mono-étape ; preset DSG→SGM disponible.</item>
///   <item>Tout changement est journalisé (auteur, horodatage, avant/après) en append-only.</item>
/// </list>
/// </summary>
public sealed class ConfigureSignOffDepthService
{
    private readonly ISignOffConfigurationStore _store;
    private readonly ISignOffAuthorization _authorization;
    private readonly ISignOffAuditSink _audit;
    private readonly IServerClock _clock;

    public ConfigureSignOffDepthService(
        ISignOffConfigurationStore store,
        ISignOffAuthorization authorization,
        ISignOffAuditSink audit,
        IServerClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Lit la configuration effective d'une portée (défaut mono-étape si non réglée).</summary>
    public async Task<SignOffDepthConfiguration> GetEffectiveAsync(string scopeKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scopeKey))
            throw new SignOffValidationException("La portée est obligatoire.");
        return await _store.GetAsync(scopeKey, cancellationToken)
               ?? SignOffDepthConfiguration.DefaultSingleStep(scopeKey);
    }

    public async Task<DepthConfigurationResult> ConfigureAsync(ConfigureDepthCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = command.Actor;

        // Garde d'accès serveur : Admin uniquement (refus par défaut + journalisation).
        if (!_authorization.CanConfigureDepth(actor))
        {
            await AuditDeniedAsync(actor, command.ScopeKey, cancellationToken);
            throw new SignOffAuthorizationException("Configuration du Sign-off réservée à l'Admin (P07).");
        }

        var previous = await _store.GetAsync(command.ScopeKey, cancellationToken);
        var previousDepth = previous?.Depth ?? SignOffDepthConfiguration.DefaultSingleStep(command.ScopeKey).Depth;

        // Construction de la nouvelle config. La validation >= 1 (0 interdit) est portée par le domaine :
        // une entrée invalide lève SignOffValidationException et la config précédente reste en vigueur.
        var next = BuildConfiguration(command);

        await _store.SaveAsync(next, cancellationToken);

        await _audit.RecordAsync(new SignOffAuditRecord
        {
            IdempotencyKey = $"signoff-config-{command.ScopeKey}-{next.Depth}-{_clock.UtcNow.Ticks}",
            EventCode = SignOffEventCodes.ApprovalRequested, // catégorie « configuration Sign-off » (métadonnée)
            ActorId = actor.ProfileId,
            ActorRole = actor.RoleCode,
            Target = SignOffTarget.Create(SignOffTargetKind.MissionPackage, $"config:{command.ScopeKey}", "config", "config"),
            OccurredAt = _clock.UtcNow,
            Summary = $"Profondeur Sign-off : {previousDepth} -> {next.Depth} (portée {command.ScopeKey})",
        }, cancellationToken);

        return new DepthConfigurationResult
        {
            ScopeKey = command.ScopeKey,
            PreviousDepth = previousDepth,
            NewDepth = next.Depth,
            Steps = next.Steps.Select(s => s.RequiredApproverRole).ToList(),
        };
    }

    private static SignOffDepthConfiguration BuildConfiguration(ConfigureDepthCommand command)
    {
        if (command.ApproverRolesInOrder is not null)
            return SignOffDepthConfiguration.FromApproverRoles(command.ScopeKey, command.ApproverRolesInOrder);

        return command.Preset switch
        {
            SignOffDepthPreset.DsgThenSgm => SignOffDepthConfiguration.PresetDsgThenSgm(command.ScopeKey),
            SignOffDepthPreset.SingleStepSgm => SignOffDepthConfiguration.DefaultSingleStep(command.ScopeKey),
            _ => throw new SignOffValidationException("Aucun preset ni liste de rôles fourni pour la configuration."),
        };
    }

    private Task AuditDeniedAsync(ActorContext actor, string scopeKey, CancellationToken ct) =>
        _audit.RecordAsync(new SignOffAuditRecord
        {
            IdempotencyKey = $"signoff-config-denied-{scopeKey}-{actor.ProfileId}-{_clock.UtcNow.Ticks}",
            EventCode = SignOffEventCodes.ApprovalRequested,
            ActorId = actor.ProfileId,
            ActorRole = actor.RoleCode,
            Target = SignOffTarget.Create(SignOffTargetKind.MissionPackage, $"config:{scopeKey}", "config", "config"),
            OccurredAt = _clock.UtcNow,
            Summary = "Tentative de configuration refusée (non-admin)",
        }, ct);
}

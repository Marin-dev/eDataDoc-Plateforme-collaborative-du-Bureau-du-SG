using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Mission.Infrastructure;

namespace EDataDoc.Modules.Mission.Application;

/// <summary>Commande de provisioning d'une mission + workspace (US-020).</summary>
public sealed record ProvisionMissionCommand
{
    public required string EngagementId { get; init; }
}

/// <summary>Résultat de provisioning : identités créées + statut initial (pour redirection UI vers /missions/{id}).</summary>
public sealed record ProvisionedMission(string MissionId, string EngagementId, MissionLifecycleStatus Status, string ReportRef);

/// <summary>
/// Service applicatif US-020 : créer une mission et son workspace en &lt; 30 s [INTÉGRATION inter-BC : BC-01].
///
/// Chaîne de gardes (toutes CÔTÉ SERVEUR) :
///   1. Autorisation rôle P03/P05 (<see cref="MissionCommandPolicy.CanProvision"/>) ; sinon 403 journalisé.
///   2. Limitation anti-création massive par utilisateur (SEC-REQ-27) ; sinon 429 journalisé.
///   3. R-ENG-04 / R-MIS-01 : provisioning refusé si l'Engagement n'est pas Approved (port BC-01) ;
///      tentative journalisée, aucun workspace créé.
///   4. Association 1:1 : refus si un workspace existe déjà pour cet Engagement (Conflict).
///
/// Atomicité (aucun orphelin) : le workspace ET son Mission Report auto-créé (R-REP-01) sont construits en
/// mémoire puis sauvegardés en UNE opération. Si la sauvegarde échoue, rien n'est committé (copy-on-read)
/// et l'utilisateur reçoit un état Erreur récupérable (503).
///
/// La classification est HÉRITÉE de l'Engagement source (BC-08) et appliquée immédiatement au workspace.
/// La transition initiale (-&gt; Provisioned) émet un événement journalisable (R-MIS-05, BC-10).
/// </summary>
public sealed class MissionProvisioningService
{
    private readonly IMissionWorkspaceStore _store;
    private readonly IMissionIdFactory _ids;
    private readonly IEngagementStateProvider _engagements;
    private readonly IProvisioningThrottle _throttle;
    private readonly IMissionAuditSink _audit;
    private readonly IClock _clock;
    private readonly IMissionMeetingPropagation _meetingPropagation;

    public MissionProvisioningService(
        IMissionWorkspaceStore store, IMissionIdFactory ids, IEngagementStateProvider engagements,
        IProvisioningThrottle throttle, IMissionAuditSink audit, IClock clock,
        IMissionMeetingPropagation? meetingPropagation = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _engagements = engagements ?? throw new ArgumentNullException(nameof(engagements));
        _throttle = throttle ?? throw new ArgumentNullException(nameof(throttle));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        // ADR-037 (R-MTG-03) : par défaut aucune propagation (tests isolés) ; le host fournit la prise réelle.
        _meetingPropagation = meetingPropagation ?? NoOpMissionMeetingPropagation.Instance;
    }

    public MissionResult<ProvisionedMission> Provision(AccessProfile actor, ProvisionMissionCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation (rôle habilité) — décision serveur.
        if (!MissionCommandPolicy.CanProvision(actor.Role))
        {
            Deny(actor, command.EngagementId, "MissionProvisionAttempt", "SecurityEvent:UnauthorizedProvisioning");
            return MissionResult<ProvisionedMission>.Forbidden();
        }

        // 2. Limitation anti-création massive (SEC-REQ-27).
        if (!_throttle.TryConsume(actor.ProfileId))
        {
            Deny(actor, command.EngagementId, "MissionProvisionAttempt", "SecurityEvent:ProvisioningRateLimited");
            return MissionResult<ProvisionedMission>.RateLimited();
        }

        // Validation d'entrée (SEC-REQ-19) — référence d'engagement bien formée.
        EngagementRef engagement;
        try { engagement = EngagementRef.Of(command.EngagementId); }
        catch (MissionValidationException ex) { return MissionResult<ProvisionedMission>.Invalid(ex.Field, ex.Message); }

        // 3. R-ENG-04 / R-MIS-01 : l'Engagement doit être Approved (port BC-01).
        var ctx = _engagements.GetProvisioningContext(engagement.Value);
        if (ctx is null || !ctx.ProvisioningAllowed)
        {
            Deny(actor, engagement.Value, "MissionProvisionAttempt", "SecurityEvent:EngagementNotApproved");
            // Message explicite serveur ; aucun workspace créé (R-ENG-04).
            return MissionResult<ProvisionedMission>.Forbidden("L'engagement doit être approuvé avant de créer la mission (R-ENG-04).");
        }

        // 4. Association 1:1 (anti-doublon).
        if (_store.ExistsForEngagement(engagement))
            return MissionResult<ProvisionedMission>.Conflict("Une mission existe déjà pour cet engagement.");

        // Construction ATOMIQUE : workspace + Mission Report auto-créé (R-REP-01), classification héritée.
        MissionWorkspace workspace;
        try
        {
            workspace = MissionWorkspace.Provision(
                MissionId.Of(_ids.NewMissionId()),
                engagement,
                ctx.Confidentiality,
                _ids.NewReportId(),
                ctx.MeetingRefs);
        }
        catch (MissionValidationException ex)
        {
            return MissionResult<ProvisionedMission>.Invalid(ex.Field, ex.Message);
        }

        // Sauvegarde en une opération. Échec -> aucun orphelin (copy-on-read), état Erreur récupérable.
        try { _store.Save(workspace); }
        catch (MissionStoreUnavailableException) { return MissionResult<ProvisionedMission>.Unavailable(); }

        // ADR-037 (R-MTG-03) : PROPAGATION des réunions de l'engagement source à la mission — dans la même
        // opération de provisioning (les réunions héritent du MissionId). La prise BC-01 journalise
        // MeetingLinkedToMission (BC-10) et garde le meetingCount cohérent. N'échoue jamais le provisioning.
        _meetingPropagation.PropagateEngagementMeetings(engagement.Value, workspace.Id.Value);

        // Événement journalisable de la transition initiale (R-MIS-05) : provisioning + report auto-créé.
        _audit.Record(new MissionAuditEntry(
            _clock.UtcNow, actor.ProfileId, "MissionWorkspaceProvisioned", workspace.Id.Value, "Recorded",
            $"engagement={engagement.Value};report={workspace.ReportRef}"));

        return MissionResult<ProvisionedMission>.Ok(
            new ProvisionedMission(workspace.Id.Value, engagement.Value, workspace.Status, workspace.ReportRef));
    }

    private void Deny(AccessProfile actor, string? missionOrEngagement, string evt, string detail) =>
        _audit.Record(new MissionAuditEntry(
            _clock.UtcNow, actor.ProfileId, evt, missionOrEngagement, "Denied", detail));
}

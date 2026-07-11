using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Domain;
using EDataDoc.Modules.Mission.Infrastructure;

namespace EDataDoc.Modules.Mission.Application;

/// <summary>
/// Service applicatif US-021 : piloter le cycle de vie d'une mission (espace central + transitions).
///
/// Lecture (<see cref="GetWorkspace"/>) : cloisonnée par confidentialité (R-ACC-02). Un profil non habilité
/// reçoit un refus NEUTRE (NotFound) — aucune fuite d'existence de mission confidentielle. Retourne l'état
/// « Vide » explicite quand la mission n'a ni demande, ni contribution/document, ni logistique (US-021).
///
/// Transition (<see cref="Transition"/>) : réservée à l'orchestrateur P03 (décision serveur). La transition
/// demandée est contrainte à une transition LÉGALE de la machine à états, gardes R-MIS-02 / R-MIS-03
/// incluses. Chaque transition acceptée est journalisée (SEC-REQ-15, R-MIS-05 : de quel état vers quel état).
/// Toute tentative hors garde est refusée et journalisée (abuse case).
///
/// La logistique C3 est filtrée par habilitation de domaine (R-ACC-04) via le port BC-08 : le service ne
/// matérialise dans la vue QUE les items que le profil peut voir (cf. US-022).
/// </summary>
public sealed class MissionWorkspaceService
{
    private readonly IMissionWorkspaceStore _store;
    private readonly MissionVisibilityPolicy _visibility;
    private readonly IDomainConfidentialityPolicy _domainPolicy;
    private readonly IMissionAuditSink _audit;
    private readonly IClock _clock;
    private readonly IMissionTransmissionGuard _transmissionGuard;

    public MissionWorkspaceService(
        IMissionWorkspaceStore store, MissionVisibilityPolicy visibility,
        IDomainConfidentialityPolicy domainPolicy, IMissionAuditSink audit, IClock clock,
        IMissionTransmissionGuard? transmissionGuard = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
        _domainPolicy = domainPolicy ?? throw new ArgumentNullException(nameof(domainPolicy));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        // DÉFAUT FAIL-CLOSED (US-052) : transmission refusée tant qu'aucun adaptateur réel n'est fourni.
        _transmissionGuard = transmissionGuard ?? FailClosedMissionTransmissionGuard.Instance;
    }

    /// <summary>Lecture de l'espace de mission (US-021). NotFound neutre si absent OU non habilité (non-divulgation).</summary>
    public MissionResult<MissionWorkspaceView> GetWorkspace(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionId id;
        try { id = MissionId.Of(missionId); }
        catch (MissionValidationException ex) { return MissionResult<MissionWorkspaceView>.Invalid(ex.Field, ex.Message); }

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult<MissionWorkspaceView>.NotFound();
        }
        catch (MissionStoreUnavailableException)
        {
            return MissionResult<MissionWorkspaceView>.Unavailable();
        }

        // R-ACC-02 : lecture cloisonnée. Non habilité -> NotFound neutre (pas de fuite d'existence).
        if (!_visibility.CanRead(actor.Role, workspace.Confidentiality))
        {
            _audit.Record(new MissionAuditEntry(
                _clock.UtcNow, actor.ProfileId, "MissionWorkspaceReadAttempt", id.Value, "Denied",
                "SecurityEvent:UnauthorizedWorkspaceRead"));
            return MissionResult<MissionWorkspaceView>.NotFound();
        }

        // Logistique filtrée par habilitation de domaine (R-ACC-04) : seuls les items visibles sont matérialisés.
        var visibleLogistics = workspace
            .LogisticsVisibleTo(l => _domainPolicy.IsEntitled(actor.Role, l.Domain, l.Classification))
            .Select(l => new LogisticsItemView(l.Id.Value, l.Type, l.Domain, l.Label, l.Classification, l.AttachedFileName))
            .ToList();

        var view = new MissionWorkspaceView(
            workspace.Id.Value,
            workspace.Engagement.Value,
            workspace.Status,
            workspace.Confidentiality,
            workspace.MeetingRefs.Count,
            workspace.InputRequestRefs.Count,
            workspace.Package is not null,
            workspace.ReportState,
            workspace.IsEmpty,
            visibleLogistics);

        return MissionResult<MissionWorkspaceView>.Ok(view);
    }

    /// <summary>
    /// PROJECTION calendrier (US-010 → US-021) : résout le <c>MissionId</c> canonique d'un Engagement SI une
    /// mission est provisionnée ET lisible par le profil (R-ACC-02). Le calendrier navigue alors par ce
    /// MissionId (toutes les opérations aval — transition, demandes, documents, clôture, logistique — clefées
    /// par MissionId fonctionnent sans repli d'identifiant). Retourne <c>null</c> sinon : aucune mission, OU
    /// mission non lisible pour ce profil — non-divulgation (le calendrier n'expose alors AUCUN lien de mission,
    /// la ligne retombe honnêtement vers l'espace engagement). PROJECTION PURE : aucune journalisation (ce n'est
    /// pas une tentative d'accès ; la garde d'accès réelle reste <see cref="GetWorkspace"/> au clic). Store
    /// indisponible → <c>null</c> (dégradation gracieuse : le calendrier reste rendu, sans lien de mission).
    /// </summary>
    public string? ResolveReadableMissionId(AccessProfile actor, string engagementId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        EngagementRef engagement;
        try { engagement = EngagementRef.Of(engagementId); }
        catch (MissionValidationException) { return null; }

        try
        {
            if (!_store.TryGetByEngagement(engagement, out var workspace))
                return null;
            // Cloisonnement (R-ACC-02) : n'expose le MissionId QUE si le profil peut lire la mission. La mission
            // hérite de la confidentialité de l'engagement (Provision) ; un profil qui voit l'engagement mais
            // n'est pas dans le groupe de lecture workspace (ex. P01 sur C2/C3) n'obtient AUCUN lien (pas de fuite,
            // pas de cul-de-sac : la ligne route vers l'espace engagement qu'il PEUT voir).
            return _visibility.CanRead(actor.Role, workspace.Confidentiality) ? workspace.Id.Value : null;
        }
        catch (MissionStoreUnavailableException)
        {
            return null;
        }
    }

    /// <summary>
    /// Rattache une demande d'inputs (par identité) au <see cref="MissionWorkspace"/> de la mission —
    /// intégration BC-03 → BC-02 (contrat interne sync, Shared Kernel <c>MissionId</c> —
    /// schemas-integration.md §BC-02↔BC-03 : référence par IDs, jamais par objet). Appelé par la prise
    /// inter-BC in-process à la création d'une <c>InputRequest</c> rattachée à une mission (US-030 → US-021) :
    /// charge le workspace, ajoute la référence (idempotent via <see cref="MissionWorkspace.AddInputRequestRef"/>)
    /// puis SAUVEGARDE (copy-on-read : la mutation n'est committée qu'au Save).
    ///
    /// No-op GRACIEUX (succès sans effet) si <paramref name="missionId"/> ou <paramref name="requestId"/> est
    /// vide, ou si la mission n'est pas (encore) provisionnée : une demande peut viser une mission non
    /// provisionnée sans faire échouer sa création. AUCUNE garde de rôle : l'autorisation de créer la demande
    /// est vérifiée EN AMONT par BC-03 ; ce rattachement est un effet de projection interne, pas une action
    /// utilisateur. L'ordre côté BC-03 (demande SAUVEGARDÉE d'abord, PUIS ce rattachement) garantit l'absence
    /// de référence orpheline (le workspace ne pointe jamais vers une demande non persistée). Store
    /// indisponible → <see cref="MissionResult.Unavailable"/> (le compteur reste à rattraper, la demande créée
    /// n'est pas perdue).
    /// </summary>
    public MissionResult LinkInputRequest(string? missionId, string? requestId)
    {
        if (string.IsNullOrWhiteSpace(missionId) || string.IsNullOrWhiteSpace(requestId))
            return MissionResult.Ok(); // No-op gracieux : demande sans mission (MissionId vide) — rien à rattacher.

        MissionId id;
        try { id = MissionId.Of(missionId); }
        catch (MissionValidationException ex) { return MissionResult.Invalid(ex.Field, ex.Message); }

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult.Ok(); // Mission non provisionnée dans BC-02 → no-op gracieux (pas d'échec de création).
        }
        catch (MissionStoreUnavailableException)
        {
            return MissionResult.Unavailable();
        }

        workspace.AddInputRequestRef(requestId); // Idempotent (dédup interne au workspace).

        try { _store.Save(workspace); }
        catch (MissionStoreUnavailableException) { return MissionResult.Unavailable(); }

        return MissionResult.Ok();
    }

    /// <summary>
    /// ADR-037 (R-MTG-03/04) — met à jour la référence d'une réunion sur l'espace mission pour garder le
    /// <c>meetingCount</c> cohérent (union héritées + mission-only). Appelé par la prise BC-01 → BC-02 (host)
    /// à la propagation au provisioning ET à la création/suppression d'une réunion mission-only. AUCUNE garde
    /// de rôle : l'autorisation de créer/propager la réunion est vérifiée EN AMONT par BC-01 ; ceci est un effet
    /// de projection interne (comme <see cref="LinkInputRequest"/>). No-op gracieux si la mission n'est pas
    /// (encore) provisionnée. Store indisponible → <see cref="MissionResult.Unavailable"/>.
    /// </summary>
    public MissionResult SetMeetingRef(string? missionId, string? meetingId, bool present)
    {
        if (string.IsNullOrWhiteSpace(missionId) || string.IsNullOrWhiteSpace(meetingId))
            return MissionResult.Ok();

        MissionId id;
        try { id = MissionId.Of(missionId); }
        catch (MissionValidationException ex) { return MissionResult.Invalid(ex.Field, ex.Message); }

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult.Ok(); // mission non provisionnée → no-op gracieux.
        }
        catch (MissionStoreUnavailableException) { return MissionResult.Unavailable(); }

        if (present) workspace.AddMeetingRef(meetingId);
        else workspace.RemoveMeetingRef(meetingId);

        try { _store.Save(workspace); }
        catch (MissionStoreUnavailableException) { return MissionResult.Unavailable(); }

        return MissionResult.Ok();
    }

    /// <summary>Fait transiter la mission (US-021). Réservé P03 ; gardes R-MIS-02/03 ; journalisation SEC-REQ-15.</summary>
    public MissionResult<MissionLifecycleStatus> Transition(AccessProfile actor, string missionId, MissionLifecycleStatus target)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionId id;
        try { id = MissionId.Of(missionId); }
        catch (MissionValidationException ex) { return MissionResult<MissionLifecycleStatus>.Invalid(ex.Field, ex.Message); }

        // Autorisation : seul l'orchestrateur P03 transite (décision serveur).
        if (!MissionCommandPolicy.CanTransition(actor.Role))
        {
            _audit.Record(new MissionAuditEntry(
                _clock.UtcNow, actor.ProfileId, "MissionTransitionAttempt", id.Value, "Denied",
                "SecurityEvent:UnauthorizedTransition"));
            return MissionResult<MissionLifecycleStatus>.Forbidden();
        }

        MissionWorkspace workspace;
        try
        {
            if (!_store.TryGet(id, out workspace))
                return MissionResult<MissionLifecycleStatus>.NotFound();
        }
        catch (MissionStoreUnavailableException)
        {
            return MissionResult<MissionLifecycleStatus>.Unavailable();
        }

        var from = workspace.Status;

        // R-SGN-01 / SEC-REQ-16 (US-052) : la mise à disposition du SG (SignedOff → Delivered) exige que la
        // version EXACTE faisant foi porte un Sign-off approuvé. La garde (autorité BC-05, référentiel BC-04)
        // est appelée AVANT la transition, sur le CHEMIN VIF. Refus = Conflict (409) avec motif neutre. On ne
        // garde QUE la transition légitime (depuis SignedOff) : les transitions illégales restent traitées par
        // la machine à états (R-MIS-02), sans masquer leur motif.
        if (target == MissionLifecycleStatus.Delivered && from == MissionLifecycleStatus.SignedOff)
        {
            var verdict = _transmissionGuard.CheckBeforeDelivery(actor, id);
            if (!verdict.Allowed)
            {
                _audit.Record(new MissionAuditEntry(
                    _clock.UtcNow, actor.ProfileId, "MissionTransmissionBlocked", id.Value, "Denied",
                    $"SecurityEvent:TransmissionBlocked;{verdict.ReasonCode}"));
                return MissionResult<MissionLifecycleStatus>.Conflict(
                    "Mise à disposition du SG refusée : la version faisant foi n'a pas de Sign-off approuvé (R-SGN-01).");
            }
        }

        try
        {
            workspace.TransitionTo(target);
        }
        catch (MissionValidationException ex)
        {
            // R-MIS-06 (IM8/W3) : garde d'ARTEFACT non satisfaite (package assemblé / version soumise manquant)
            // -> refus explicite Conflict (409), distinct d'une transition hors séquence (422). Journalisé.
            if (ex.Field == "artifact")
            {
                _audit.Record(new MissionAuditEntry(
                    _clock.UtcNow, actor.ProfileId, "MissionTransitionRejected", id.Value, "Denied",
                    $"SecurityEvent:MissingArtifact;{from}->{target}"));
                return MissionResult<MissionLifecycleStatus>.Conflict(ex.Message);
            }

            // Abuse case : transition hors garde (ex. Delivered sans SignedOff) -> refus + journalisation.
            _audit.Record(new MissionAuditEntry(
                _clock.UtcNow, actor.ProfileId, "MissionTransitionRejected", id.Value, "Denied",
                $"SecurityEvent:IllegalTransition;{from}->{target}"));
            return MissionResult<MissionLifecycleStatus>.Invalid(ex.Field, ex.Message);
        }

        try { _store.Save(workspace); }
        catch (MissionStoreUnavailableException) { return MissionResult<MissionLifecycleStatus>.Unavailable(); }

        // R-MIS-05 / SEC-REQ-15 : transition journalisée (de quel état vers quel état).
        _audit.Record(new MissionAuditEntry(
            _clock.UtcNow, actor.ProfileId, "MissionStatusChanged", id.Value, "Recorded", $"{from}->{target}"));

        return MissionResult<MissionLifecycleStatus>.Ok(workspace.Status);
    }
}

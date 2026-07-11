using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Application;

// ================================================================================================
//  US-095 / ADR-036 — Surface applicative ENTRANTE Request Calendar (BC-01, module Planning).
//  Extension strictement ADDITIVE : réutilise PlanningResult<T>, FailureKind, IPlanningAuditSink,
//  DecisionAction et l'enum DecisionStatus existants. Aucun nouveau BC / module / port d'audit.
// ================================================================================================

/// <summary>Commande de soumission d'une demande de participation (US-095). L'auteur, l'horodatage et la
/// Direction émettrice NE sont PAS pris du client : l'auteur/horodatage viennent du serveur (SEC-REQ-17) et
/// la Direction est VALIDÉE contre la portée du demandeur (R-PRQ-04). <see cref="DepartmentCode"/> est optionnel
/// (défaut = l'unique Direction couverte).</summary>
public sealed record SubmitParticipationRequestCommand
{
    public required string? Subject { get; init; }
    public required string? Justification { get; init; }
    public required string? TargetReference { get; init; }
    public string? DepartmentCode { get; init; }
    public string? RelatedEngagementId { get; init; }
}

/// <summary>Commande de décision d'une demande de participation (US-095). L'auteur/horodatage sont résolus
/// serveur ; le commentaire est OBLIGATOIRE pour Decline (R-PRQ-03).</summary>
public sealed record RecordParticipationDecisionCommand
{
    public required string ParticipationRequestId { get; init; }
    public required DecisionAction Action { get; init; }
    public string? Comment { get; init; }
}

/// <summary>Résumé de décision projeté dans une ligne de liste. NULL tant que Pending (rien à divulguer).</summary>
public sealed record ParticipationDecisionSummary(DecisionStatus Status, DateTimeOffset DecidedAtUtc, string? Comment);

/// <summary>Ligne de liste d'une demande de participation. <see cref="RequestingDepartment"/> n'est renseigné
/// que sur la file entrante (décideur) — jamais divulgué à la Direction sur « mes demandes ».</summary>
public sealed record ParticipationRequestListItem(
    string ParticipationRequestId,
    string Subject,
    string TargetReference,
    DecisionStatus Status,
    DateTimeOffset SubmittedAtUtc,
    string? RequestingDepartment,
    ParticipationDecisionSummary? Decision);

/// <summary>Décision détaillée (valeurs nulles tant que Pending).</summary>
public sealed record ParticipationDecisionDetail(
    DecisionStatus Status, string? DecidedByProfileId, DateTimeOffset? DecidedAtUtc, string? Comment);

/// <summary>Vue détaillée d'une demande de participation (récap + décision) pour le détail Department / décideur.</summary>
public sealed record ParticipationRequestDetailView(
    string ParticipationRequestId,
    string RequestingDepartment,
    string Subject,
    string Justification,
    string TargetReference,
    string? RelatedEngagementId,
    DecisionStatus Status,
    DateTimeOffset SubmittedAtUtc,
    ParticipationDecisionDetail Decision);

/// <summary>
/// Service applicatif US-095 : SOUMET une demande de participation à l'état Pending. Garde SERVEUR P04/P06
/// (SEC-REQ-05) ; toute tentative non habilitée est refusée ET journalisée comme événement de sécurité. La
/// Direction émettrice est RÉSOLUE/VALIDÉE contre la portée du demandeur (R-PRQ-04, jamais un paramètre client) :
/// un code hors portée est refusé par un 404 NEUTRE (non-divulgation d'une autre Direction). Horodatage serveur
/// (SEC-REQ-17), neutralisation des textes (SEC-REQ-19), journalisation de la soumission (SEC-REQ-15).
/// </summary>
public sealed class SubmitParticipationRequestService
{
    private readonly IParticipationRequestStore _store;
    private readonly IParticipationRequestIdFactory _ids;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;

    public SubmitParticipationRequestService(
        IParticipationRequestStore store, IParticipationRequestIdFactory ids, IPlanningAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public PlanningResult<ParticipationRequest> Submit(AccessProfile actor, SubmitParticipationRequestCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Garde soumission habilitée (P04/P06). Abuse case : refus serveur + événement de SÉCURITÉ journalisé.
        if (!ParticipationRequestPolicy.CanSubmit(actor.Role))
        {
            AuditDenied(actor, requestId: null, "ParticipationRequestSubmitAttempt", "SecurityEvent:Unauthorized");
            return PlanningResult<ParticipationRequest>.Forbidden();
        }

        // 2. Résolution/validation de la Direction émettrice contre la portée (R-PRQ-04) — jamais un code hors portée.
        var scope = actor.Scope;
        Department department;
        if (!string.IsNullOrWhiteSpace(command.DepartmentCode))
        {
            Department requested;
            try { requested = Department.Of(command.DepartmentCode); }
            catch (ArgumentException) { return PlanningResult<ParticipationRequest>.Invalid("departmentCode", "Code de Direction invalide."); }

            // Non-divulgation : une Direction hors portée est refusée par un 404 NEUTRE (pas d'oracle d'existence).
            if (!scope.Covers(requested))
                return PlanningResult<ParticipationRequest>.NotFound();
            department = requested;
        }
        else if (!scope.AllDepartments && scope.Departments.Count == 1)
        {
            department = scope.Departments.First();
        }
        else
        {
            // Portée multi-Directions (ou transverse) sans code fourni : ambigu → 422 sur le champ.
            return PlanningResult<ParticipationRequest>.Invalid("departmentCode", "Précisez la Direction émettrice de la demande.");
        }

        // 3. Construction + validation par le domaine (Pending, neutralisation/bornage, horodatage serveur).
        ParticipationRequest request;
        try
        {
            EngagementId? related = string.IsNullOrWhiteSpace(command.RelatedEngagementId)
                ? null
                : EngagementId.Of(command.RelatedEngagementId);

            request = ParticipationRequest.Submit(
                ParticipationRequestId.Of(_ids.NewId()),
                department, actor.ProfileId,
                command.Subject, command.Justification, command.TargetReference,
                related, _clock.UtcNow);
        }
        catch (PlanningValidationException ex)
        {
            return PlanningResult<ParticipationRequest>.Invalid(ex.Field, ex.Message);
        }

        // 4. Persistance (état Erreur si indisponible ; rien de committé, la saisie n'est pas perdue côté client).
        try
        {
            _store.Save(request);
        }
        catch (ParticipationRequestStoreUnavailableException)
        {
            return PlanningResult<ParticipationRequest>.Unavailable();
        }

        // 5. Journalisation inaltérable de la soumission (qui / quand / quoi) — SEC-REQ-15, catalogue BC-10.
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ParticipationRequestSubmitted", request.Id.Value, "Recorded",
            Detail: $"Department={request.RequestingDepartment.Code}"));

        return PlanningResult<ParticipationRequest>.Ok(request);
    }

    private void AuditDenied(AccessProfile actor, string? requestId, string evt, string detail) =>
        _audit.Record(new PlanningAuditEntry(_clock.UtcNow, actor.ProfileId, evt, requestId, "Denied", detail));
}

/// <summary>
/// Service applicatif US-095 : trace une décision de participation (Approve/Decline) — MIROIR d'
/// <see cref="EngagementDecisionService"/>. Garde SERVEUR décideur (P02/P05, SEC-REQ-05) ; toute tentative non
/// habilitée est refusée ET journalisée comme événement de sécurité, l'état restant Pending. Horodatage serveur
/// (SEC-REQ-17), commentaire obligatoire au refus (R-PRQ-03), immutabilité (aucune réécriture d'une décision
/// terminale — R-PRQ-02). Le décideur voit toutes les demandes entrantes : aucun cloisonnement Department sur
/// la décision (contrairement à la lecture Department).
/// </summary>
public sealed class ParticipationDecisionService
{
    private readonly IParticipationRequestStore _store;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;

    public ParticipationDecisionService(IParticipationRequestStore store, IPlanningAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public PlanningResult<ParticipationDecision> Decide(AccessProfile actor, RecordParticipationDecisionCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Garde décideur habilité (P02/P05). Abuse case : refus serveur + événement de SÉCURITÉ journalisé.
        if (!ParticipationRequestPolicy.CanDecide(actor.Role))
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ParticipationDecisionAttempt", command.ParticipationRequestId, "Denied",
                "SecurityEvent:UnauthorizedParticipationDecision"));
            return PlanningResult<ParticipationDecision>.Forbidden();
        }

        // 2. Chargement (clone copy-on-read : une mutation locale non persistée sera abandonnée).
        ParticipationRequestId id;
        try { id = ParticipationRequestId.Of(command.ParticipationRequestId); }
        catch (PlanningValidationException ex) { return PlanningResult<ParticipationDecision>.Invalid(ex.Field, ex.Message); }

        if (!_store.TryGet(id, out var request))
            return PlanningResult<ParticipationDecision>.NotFound();

        // 3. Construction du VO décision (horodatage SERVEUR, commentaire neutralisé/obligatoire au refus).
        ParticipationDecision decision;
        try
        {
            var status = command.Action == DecisionAction.Approve ? DecisionStatus.Approved : DecisionStatus.Declined;
            decision = ParticipationDecision.Record(status, actor.ProfileId, _clock.UtcNow, command.Comment);
            request.RecordDecision(decision); // transition depuis Pending uniquement (immutabilité)
        }
        catch (PlanningValidationException ex)
        {
            return PlanningResult<ParticipationDecision>.Invalid(ex.Field, ex.Message);
        }

        // 4. Persistance. Si indisponible : rien n'est committé, l'état de la demande reste Pending.
        try
        {
            _store.Save(request);
        }
        catch (ParticipationRequestStoreUnavailableException)
        {
            return PlanningResult<ParticipationDecision>.Unavailable();
        }

        // 5. Journalisation inaltérable de la décision (qui / quand / quoi) — SEC-REQ-15, catalogue BC-10.
        _audit.Record(new PlanningAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ParticipationDecisionRecorded", request.Id.Value, "Recorded",
            Detail: decision.Status.ToString()));

        return PlanningResult<ParticipationDecision>.Ok(decision);
    }
}

/// <summary>
/// Projections de LECTURE de la surface Request Calendar (US-095). « Mes demandes » (Department, cloisonnées
/// R-PRQ-04) et « demandes entrantes » (décideur, toutes). Le cloisonnement est appliqué EN AMONT du client via
/// <c>PermissionScope.Covers</c> (jamais un post-filtrage côté client). Un accès direct hors périmètre renvoie
/// un 404 NEUTRE (non-divulgation, AB-01) et la tentative est journalisée en événement de sécurité (SEC-REQ-15).
/// </summary>
public sealed class ParticipationRequestReader
{
    private readonly IParticipationRequestStore _store;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;

    public ParticipationRequestReader(IParticipationRequestStore store, IPlanningAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// « Mes demandes » : demandes de la (des) Direction(s) couverte(s) par le demandeur (R-PRQ-04).
    ///
    /// #13a — RÉSERVÉ AUX RÔLES CONTRIBUTEURS (P04/P06, mêmes rôles que <see cref="ParticipationRequestPolicy.CanSubmit"/>).
    /// Diagnostic : un décideur (P02/P05) à portée transverse (<c>AllDepartments</c>) « couvre » Finance et voyait
    /// donc des lignes dans « mes demandes » — incohérent avec le libellé front « Demandes de participation de MA
    /// Direction » et avec le partage de responsabilité (les décideurs utilisent <see cref="Incoming"/>). La garde
    /// de rôle renvoie un 403 NEUTRE journalisé (événement de sécurité) hors contributeurs ; le cloisonnement par
    /// Direction (R-PRQ-04) reste appliqué EN PLUS pour les contributeurs (jamais un post-filtrage client).
    /// </summary>
    public PlanningResult<IReadOnlyList<ParticipationRequestListItem>> Mine(AccessProfile actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // #13a : « mes demandes » n'a de sens que pour un rôle qui SOUMET des demandes (P04/P06). Un décideur
        // (P02/P05) ou tout autre rôle → 403 NEUTRE journalisé (pas de fuite : indistinct d'une absence de droit).
        if (!ParticipationRequestPolicy.CanSubmit(actor.Role))
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ParticipationMineAttempt", null, "Denied", "SecurityEvent:Unauthorized"));
            return PlanningResult<IReadOnlyList<ParticipationRequestListItem>>.Forbidden();
        }

        IReadOnlyList<ParticipationRequest> all;
        try { all = _store.All(); }
        catch (ParticipationRequestStoreUnavailableException) { return PlanningResult<IReadOnlyList<ParticipationRequestListItem>>.Unavailable(); }

        var items = all
            .Where(r => actor.Scope.Covers(r.RequestingDepartment))
            .OrderByDescending(r => r.SubmittedAtUtc)
            .Select(r => ToListItem(r, includeDepartment: false))
            .ToList();

        return PlanningResult<IReadOnlyList<ParticipationRequestListItem>>.Ok(items);
    }

    /// <summary>« Demandes entrantes » : toutes les demandes, réservé au décideur habilité (P02/P05).</summary>
    public PlanningResult<IReadOnlyList<ParticipationRequestListItem>> Incoming(AccessProfile actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!ParticipationRequestPolicy.CanDecide(actor.Role))
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ParticipationIncomingAttempt", null, "Denied", "SecurityEvent:Unauthorized"));
            return PlanningResult<IReadOnlyList<ParticipationRequestListItem>>.Forbidden();
        }

        IReadOnlyList<ParticipationRequest> all;
        try { all = _store.All(); }
        catch (ParticipationRequestStoreUnavailableException) { return PlanningResult<IReadOnlyList<ParticipationRequestListItem>>.Unavailable(); }

        var items = all
            .OrderBy(r => r.Status != DecisionStatus.Pending) // à décider d'abord
            .ThenBy(r => r.SubmittedAtUtc)
            .Select(r => ToListItem(r, includeDepartment: true))
            .ToList();

        return PlanningResult<IReadOnlyList<ParticipationRequestListItem>>.Ok(items);
    }

    /// <summary>Détail d'une demande : demandeur cloisonné (portée couvrante) OU décideur. Hors périmètre → 404 neutre.</summary>
    public PlanningResult<ParticipationRequestDetailView> Detail(AccessProfile actor, string participationRequestId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        ParticipationRequestId id;
        try { id = ParticipationRequestId.Of(participationRequestId); }
        catch (PlanningValidationException) { return PlanningResult<ParticipationRequestDetailView>.NotFound(); }

        ParticipationRequest request;
        try
        {
            if (!_store.TryGet(id, out request))
                return PlanningResult<ParticipationRequestDetailView>.NotFound();
        }
        catch (ParticipationRequestStoreUnavailableException)
        {
            return PlanningResult<ParticipationRequestDetailView>.Unavailable();
        }

        var isDecider = ParticipationRequestPolicy.CanDecide(actor.Role);
        var covers = actor.Scope.Covers(request.RequestingDepartment);
        if (!isDecider && !covers)
        {
            // Cloisonnement (R-PRQ-04) : accès hors périmètre → tentative journalisée (SEC-REQ-15), refus NEUTRE 404.
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ParticipationAccessAttempt", request.Id.Value, "Denied",
                "SecurityEvent:UnauthorizedParticipationAccess"));
            return PlanningResult<ParticipationRequestDetailView>.NotFound();
        }

        return PlanningResult<ParticipationRequestDetailView>.Ok(ToDetail(request));
    }

    private static ParticipationRequestListItem ToListItem(ParticipationRequest r, bool includeDepartment)
    {
        var d = r.Decision;
        var summary = d.IsPending ? null : new ParticipationDecisionSummary(d.Status, d.DecidedAtUtc, d.Comment);
        return new ParticipationRequestListItem(
            r.Id.Value, r.Subject, r.TargetReference, r.Status, r.SubmittedAtUtc,
            includeDepartment ? r.RequestingDepartment.Code : null, summary);
    }

    private static ParticipationRequestDetailView ToDetail(ParticipationRequest r)
    {
        var d = r.Decision;
        var decision = d.IsPending
            ? new ParticipationDecisionDetail(DecisionStatus.Pending, null, null, null)
            : new ParticipationDecisionDetail(d.Status, d.DecidedByProfileId, d.DecidedAtUtc, d.Comment);

        return new ParticipationRequestDetailView(
            r.Id.Value, r.RequestingDepartment.Code, r.Subject, r.Justification, r.TargetReference,
            r.RelatedEngagement?.Value, r.Status, r.SubmittedAtUtc, decision);
    }
}

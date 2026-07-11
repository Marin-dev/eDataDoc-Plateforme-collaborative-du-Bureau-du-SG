using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Planning.Domain;

/// <summary>Identité de l'agrégat <see cref="ParticipationRequest"/> (ADR-036 §1 : ParticipationRequestId).</summary>
public sealed record ParticipationRequestId
{
    public string Value { get; }

    private ParticipationRequestId(string value) => Value = value;

    public static ParticipationRequestId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new PlanningValidationException("ParticipationRequestId", "ParticipationRequestId requis.");
        return new ParticipationRequestId(value.Trim());
    }

    /// <summary>Nouvelle identité (déléguée à un fournisseur d'identité pour rester déterministe en test).</summary>
    public static ParticipationRequestId New(Func<string> idFactory) => Of(idFactory());

    public override string ToString() => Value;
}

/// <summary>
/// Agrégat racine <c>ParticipationRequest</c> (BC-01, ADR-036 / US-095) — la surface ENTRANTE Department-facing
/// du Request Calendar : une Direction (P04/P06) demande la participation du Secrétaire Général à un événement,
/// la plateforme la matérialise à l'état <b>Pending</b>, le Bureau du SG (P02/P05) la traite (Approved/Declined
/// + commentaire), et la Direction retrouve visiblement le statut et le commentaire.
///
/// Aligné sur les patrons d'<see cref="Engagement"/> : append-only, horodatage serveur, neutralisation à la
/// frontière (SEC-REQ-19), <see cref="Rehydrate"/> pour la persistance / copy-on-read. AUCUNE FK inter-module :
/// la Direction est un VO copié (<see cref="Department"/>, BC-08) ; l'événement visé est une référence par
/// identité OPTIONNELLE (<see cref="EngagementId"/>), jamais une relation dure (ADR-001).
///
/// Invariants (R-PRQ-01..06, ADR-036 §1) : naît Pending ; machine Pending → Approved/Declined uniquement ;
/// décision terminale immuable ; commentaire obligatoire au refus ; horodatage serveur ; textes bornés/neutralisés.
/// Le cloisonnement Department (R-PRQ-04) est appliqué par la COUCHE APPLICATION via <c>PermissionScope.Covers</c>.
/// </summary>
public sealed class ParticipationRequest
{
    private readonly List<ParticipationDecision> _decisionHistory = new();

    public ParticipationRequestId Id { get; }

    /// <summary>Direction émettrice — CLÉ de cloisonnement (R-PRQ-04). Résolue serveur depuis la portée du demandeur.</summary>
    public Department RequestingDepartment { get; }

    /// <summary>Auteur résolu serveur (<c>AccessProfile.ProfileId</c>), jamais fourni par le client.</summary>
    public string SubmittedByProfileId { get; }

    public string Subject { get; }
    public string Justification { get; }
    public string TargetReference { get; }

    /// <summary>Lien OPTIONNEL par identité vers un Engagement existant (aucune orchestration auto au MVP).</summary>
    public EngagementId? RelatedEngagement { get; }

    /// <summary>Horodatage SERVEUR de la soumission (SEC-REQ-17).</summary>
    public DateTimeOffset SubmittedAtUtc { get; }

    /// <summary>Décision COURANTE (VO immuable). Initialement <see cref="ParticipationDecision.Pending"/> (R-PRQ-01).</summary>
    public ParticipationDecision Decision { get; private set; }

    /// <summary>Historique tracé des décisions (aucun écrasement silencieux — R-PRQ-02).</summary>
    public IReadOnlyList<ParticipationDecision> DecisionHistory => _decisionHistory;

    /// <summary>Statut dérivé ∈ {Pending, Approved, Declined}.</summary>
    public DecisionStatus Status => Decision.Status;

    private ParticipationRequest(
        ParticipationRequestId id, Department department, string submittedBy, string subject,
        string justification, string targetReference, EngagementId? relatedEngagement, DateTimeOffset submittedAt)
    {
        Id = id;
        RequestingDepartment = department;
        SubmittedByProfileId = submittedBy;
        Subject = subject;
        Justification = justification;
        TargetReference = targetReference;
        RelatedEngagement = relatedEngagement;
        SubmittedAtUtc = submittedAt;
        Decision = ParticipationDecision.Pending();
    }

    /// <summary>
    /// Soumet une demande de participation à l'état Pending (US-095). Neutralise/borne Subject (≤200),
    /// Justification (≤1000) et TargetReference (≤200) — SEC-REQ-19 ; horodatage serveur — SEC-REQ-17.
    /// </summary>
    public static ParticipationRequest Submit(
        ParticipationRequestId id,
        Department department,
        string submittedByProfileId,
        string? subject,
        string? justification,
        string? targetReference,
        EngagementId? relatedEngagement,
        DateTimeOffset serverTimestampUtc)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(department);
        if (string.IsNullOrWhiteSpace(submittedByProfileId))
            throw new PlanningValidationException("submittedBy", "L'auteur de la demande est requis (résolu serveur).");

        var safeSubject = PlanningText.Sanitize(subject, "subject", maxLength: 200);
        var safeJustification = PlanningText.Sanitize(justification, "justification", maxLength: 1000);
        var safeTarget = PlanningText.Sanitize(targetReference, "targetReference", maxLength: 200);

        return new ParticipationRequest(
            id, department, submittedByProfileId.Trim(), safeSubject, safeJustification, safeTarget,
            relatedEngagement, serverTimestampUtc);
    }

    /// <summary>
    /// Reconstruit une demande depuis un état déjà validé (persistance / clone copy-on-read). N'applique PAS
    /// la neutralisation (état persisté déjà conforme) ; l'ordre de l'historique est préservé ; la décision
    /// courante = dernière entrée (ou Pending).
    /// </summary>
    public static ParticipationRequest Rehydrate(
        ParticipationRequestId id, Department department, string submittedBy, string subject,
        string justification, string targetReference, EngagementId? relatedEngagement, DateTimeOffset submittedAt,
        IEnumerable<ParticipationDecision> decisionHistory)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(department);
        var request = new ParticipationRequest(
            id, department, submittedBy, subject, justification, targetReference, relatedEngagement, submittedAt);
        foreach (var d in decisionHistory ?? Enumerable.Empty<ParticipationDecision>())
        {
            request._decisionHistory.Add(d);
            request.Decision = d;
        }
        return request;
    }

    /// <summary>
    /// Trace une décision de participation (US-095). Transition depuis Pending UNIQUEMENT : une décision
    /// terminale n'est jamais écrasée (réouverture = post-MVP, R-PRQ-02). L'horodatage et l'auteur viennent
    /// du serveur. Émet conceptuellement <c>ParticipationDecisionRecorded</c> (BC-10).
    /// </summary>
    public ParticipationDecision RecordDecision(ParticipationDecision decision)
    {
        ArgumentNullException.ThrowIfNull(decision);
        if (Decision.IsTerminal)
            throw new PlanningValidationException(
                "action", "La décision de participation est déjà prise (réouverture hors périmètre MVP).");

        _decisionHistory.Add(decision);
        Decision = decision;
        return decision;
    }
}

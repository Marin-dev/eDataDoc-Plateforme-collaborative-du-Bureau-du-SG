namespace EDataDoc.Modules.Audit.Domain;

/// <summary>
/// Type d'événement significatif journalisé (Value Object).
/// Libellé FR affiché / code canonique EN — cf. convention bilingue (DEC-0021).
/// Fermé aux catégories « significatives » du catalogue d'événements du domaine
/// (domain-model.md) : transitions de statut de mission (R-MIS-05), approbations
/// (R-SGN-02), publications/dépublications (R-REP-02/03), et purge de rétention tracée
/// (DEC-0022). Toute écriture valide son type avant append (validation des entrées, US-004).
/// </summary>
public sealed record AuditEventType
{
    /// <summary>Code canonique EN, non vide, stable, non sensible.</summary>
    public string Code { get; }

    private AuditEventType(string code) => Code = code;

    // ---- Catalogue des événements significatifs (domain-model.md §catalogue) ----

    /// <summary>Transition d'état d'une mission (R-MIS-05).</summary>
    public static readonly AuditEventType MissionStatusChanged = new("MissionStatusChanged");

    /// <summary>Décision d'approbation enregistrée : qui / quand / version (R-SGN-02).</summary>
    public static readonly AuditEventType ApprovalGranted = new("ApprovalGranted");

    /// <summary>Changements demandés lors d'un sign-off (R-SGN-03).</summary>
    public static readonly AuditEventType ChangesRequested = new("ChangesRequested");

    /// <summary>Approbation rejetée (R-SGN-03).</summary>
    public static readonly AuditEventType ApprovalRejected = new("ApprovalRejected");

    /// <summary>Publication d'un mission report (R-REP-02/03).</summary>
    public static readonly AuditEventType MissionReportPublished = new("MissionReportPublished");

    /// <summary>Dépublication d'un mission report (R-REP-03).</summary>
    public static readonly AuditEventType MissionReportUnpublished = new("MissionReportUnpublished");

    /// <summary>Purge d'entrées en fin de rétention — elle-même tracée (DEC-0022).</summary>
    public static readonly AuditEventType RetentionPurgeExecuted = new("RetentionPurgeExecuted");

    // ---- Complétion du catalogue fermé (DEC-0073) : événements significatifs réellement produits ----
    // Le catalogue RESTE fermé (seuls des événements internes de confiance sont journalisables — US-004,
    // validation des entrées). Il est COMPLÉTÉ, non ouvert : les types ci-dessous manquaient alors que
    // d'autres modules les produisent déjà.

    /// <summary>Décision d'engagement enregistrée (accept/refus d'une invitation SG) — BC-01, US-012.</summary>
    public static readonly AuditEventType EngagementDecisionRecorded = new("EngagementDecisionRecorded");

    /// <summary>Ajout d'une réunion au calendrier d'une mission — BC-01, US-023.</summary>
    public static readonly AuditEventType MeetingAdded = new("MeetingAdded");

    /// <summary>Demande d'approbation soumise au sign-off — BC-04/BC-06, US-044.</summary>
    public static readonly AuditEventType ApprovalRequested = new("ApprovalRequested");

    /// <summary>Demande de participation soumise (Request Calendar entrant) — BC-01, US-095 / ADR-036.</summary>
    public static readonly AuditEventType ParticipationRequestSubmitted = new("ParticipationRequestSubmitted");

    /// <summary>Décision de participation enregistrée (Approve/Decline du SG) — BC-01, US-095 / ADR-036.</summary>
    public static readonly AuditEventType ParticipationDecisionRecorded = new("ParticipationDecisionRecorded");

    private static readonly IReadOnlyDictionary<string, AuditEventType> Known =
        new[]
        {
            MissionStatusChanged, ApprovalGranted, ChangesRequested, ApprovalRejected,
            MissionReportPublished, MissionReportUnpublished, RetentionPurgeExecuted,
            EngagementDecisionRecorded, MeetingAdded, ApprovalRequested,
            ParticipationRequestSubmitted, ParticipationDecisionRecorded,
        }.ToDictionary(t => t.Code, StringComparer.Ordinal);

    /// <summary>
    /// Reconstruit un type depuis son code canonique. Rejette tout code inconnu :
    /// seuls les événements significatifs internes de confiance sont journalisables (US-004,
    /// validation des entrées). Utilisé par l'infrastructure lors de la relecture.
    /// </summary>
    public static AuditEventType FromCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new AuditValidationException("Le code d'un type d'événement d'audit est obligatoire.");

        if (!Known.TryGetValue(code, out var type))
            throw new AuditValidationException($"Type d'événement d'audit non reconnu : '{code}'.");

        return type;
    }

    public override string ToString() => Code;
}

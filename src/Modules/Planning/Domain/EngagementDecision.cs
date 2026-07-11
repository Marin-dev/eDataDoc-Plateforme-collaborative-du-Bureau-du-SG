namespace EDataDoc.Modules.Planning.Domain;

/// <summary>
/// Value Object <c>EngagementDecision</c> (domain-model.md §BC-01, US-012).
/// Immuable : porte le statut, l'auteur (résolu serveur), l'horodatage SERVEUR (SEC-REQ-17)
/// et la justification. Une nouvelle décision est une NOUVELLE instance tracée, jamais un
/// écrasement silencieux (l'historique est conservé par l'agrégat).
/// </summary>
public sealed record EngagementDecision
{
    public DecisionStatus Status { get; }

    /// <summary>Identité du décideur, résolue côté serveur (jamais fournie par le client).</summary>
    public string DecidedByProfileId { get; }

    /// <summary>Horodatage SERVEUR de la décision (SEC-REQ-17), jamais une valeur client.</summary>
    public DateTimeOffset DecidedAtUtc { get; }

    /// <summary>Justification neutralisée. Obligatoire pour <see cref="DecisionStatus.Declined"/> (US-012).</summary>
    public string? Rationale { get; }

    private EngagementDecision(DecisionStatus status, string decidedBy, DateTimeOffset decidedAt, string? rationale)
    {
        Status = status;
        DecidedByProfileId = decidedBy;
        DecidedAtUtc = decidedAt;
        Rationale = rationale;
    }

    /// <summary>Décision initiale implicite : Pending (aucune décision prise, US-011).</summary>
    public static EngagementDecision Pending() =>
        new(DecisionStatus.Pending, decidedBy: "(system)", decidedAt: default, rationale: null);

    /// <summary>
    /// Fabrique une décision Approve/Decline. Neutralise la justification et impose l'horodatage serveur.
    /// Lève <see cref="PlanningValidationException"/> si une justification est requise et absente (Decline).
    /// </summary>
    public static EngagementDecision Record(
        DecisionStatus status,
        string decidedByProfileId,
        DateTimeOffset serverTimestampUtc,
        string? rationale)
    {
        if (status == DecisionStatus.Pending)
            throw new PlanningValidationException("action", "Une décision doit être Approve ou Decline.");
        if (string.IsNullOrWhiteSpace(decidedByProfileId))
            throw new PlanningValidationException("decidedBy", "L'auteur de la décision est requis (résolu serveur).");

        // R-ENG (US-012) : la justification est obligatoire pour Decline.
        if (status == DecisionStatus.Declined && string.IsNullOrWhiteSpace(rationale))
            throw new PlanningValidationException("rationale", "Un motif est obligatoire pour refuser un engagement.");

        // Justification neutralisée (anti-XSS) si présente ; bornée à une longueur raisonnable.
        var safeRationale = string.IsNullOrWhiteSpace(rationale)
            ? null
            : PlanningText.Sanitize(rationale, "rationale", maxLength: 1000);

        return new EngagementDecision(status, decidedByProfileId.Trim(), serverTimestampUtc, safeRationale);
    }

    public bool IsPending => Status == DecisionStatus.Pending;
    public bool IsApproved => Status == DecisionStatus.Approved;
    public bool IsTerminal => Status is DecisionStatus.Approved or DecisionStatus.Declined;
}

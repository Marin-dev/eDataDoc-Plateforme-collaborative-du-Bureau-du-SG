namespace EDataDoc.Modules.Planning.Domain;

/// <summary>
/// Value Object <c>ParticipationDecision</c> (ADR-036 §1, US-095) — miroir de <see cref="EngagementDecision"/>.
/// Immuable : porte le statut, l'auteur (résolu serveur), l'horodatage SERVEUR (SEC-REQ-17) et le commentaire.
/// Réutilise l'enum existant <see cref="DecisionStatus"/> {Pending, Approved, Declined} (aucun nouvel enum).
/// Une nouvelle décision est une NOUVELLE instance tracée, jamais un écrasement (l'historique est conservé
/// par l'agrégat — R-PRQ-02). Le commentaire est OBLIGATOIRE au refus (R-PRQ-03) et lisible par la Direction
/// demandeuse une fois la décision prise (transparence O1).
/// </summary>
public sealed record ParticipationDecision
{
    public DecisionStatus Status { get; }

    /// <summary>Identité du décideur, résolue côté serveur (jamais fournie par le client).</summary>
    public string DecidedByProfileId { get; }

    /// <summary>Horodatage SERVEUR de la décision (SEC-REQ-17), jamais une valeur client.</summary>
    public DateTimeOffset DecidedAtUtc { get; }

    /// <summary>Commentaire neutralisé. Obligatoire pour <see cref="DecisionStatus.Declined"/> (R-PRQ-03).</summary>
    public string? Comment { get; }

    private ParticipationDecision(DecisionStatus status, string decidedBy, DateTimeOffset decidedAt, string? comment)
    {
        Status = status;
        DecidedByProfileId = decidedBy;
        DecidedAtUtc = decidedAt;
        Comment = comment;
    }

    /// <summary>Décision initiale implicite : Pending (aucune décision prise — R-PRQ-01).</summary>
    public static ParticipationDecision Pending() =>
        new(DecisionStatus.Pending, decidedBy: "(system)", decidedAt: default, comment: null);

    /// <summary>
    /// Fabrique une décision Approve/Decline. Neutralise le commentaire et impose l'horodatage serveur.
    /// Lève <see cref="PlanningValidationException"/> si un commentaire est requis et absent (Decline — R-PRQ-03).
    /// </summary>
    public static ParticipationDecision Record(
        DecisionStatus status,
        string decidedByProfileId,
        DateTimeOffset serverTimestampUtc,
        string? comment)
    {
        if (status == DecisionStatus.Pending)
            throw new PlanningValidationException("action", "Une décision doit être Approve ou Decline.");
        if (string.IsNullOrWhiteSpace(decidedByProfileId))
            throw new PlanningValidationException("decidedBy", "L'auteur de la décision est requis (résolu serveur).");

        // R-PRQ-03 (US-095) : le commentaire est obligatoire pour refuser une demande de participation.
        if (status == DecisionStatus.Declined && string.IsNullOrWhiteSpace(comment))
            throw new PlanningValidationException("comment", "Un commentaire est obligatoire pour refuser une demande de participation.");

        // Commentaire neutralisé (anti-XSS au stockage : bornage + caractères de contrôle) si présent.
        var safeComment = string.IsNullOrWhiteSpace(comment)
            ? null
            : PlanningText.Sanitize(comment, "comment", maxLength: 1000);

        return new ParticipationDecision(status, decidedByProfileId.Trim(), serverTimestampUtc, safeComment);
    }

    public bool IsPending => Status == DecisionStatus.Pending;
    public bool IsApproved => Status == DecisionStatus.Approved;
    public bool IsTerminal => Status is DecisionStatus.Approved or DecisionStatus.Declined;
}

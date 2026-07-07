using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>Nature d'un échec applicatif. Pilote le mapping HTTP (403 neutre / 422 / 404 / 503).</summary>
public enum FailureKind
{
    None,
    Validation,   // entrée invalide → 422 + message de champ
    Forbidden,    // non autorisé (refus serveur) → 403 NEUTRE, sans fuite
    NotFound,     // ressource absente ou hors périmètre → refus neutre (non-divulgation)
    Conflict,     // transition d'état interdite (machine à états) → 409 / message actionnable
    Unavailable   // service indisponible → 503, état Erreur avec reprise
}

/// <summary>
/// Résultat d'une commande BC-03 sans valeur de retour. En cas d'échec, <see cref="Field"/>/<see cref="Message"/>
/// restent CÔTÉ SERVEUR ; la couche HTTP renvoie un message neutre pour Forbidden/NotFound (non-divulgation).
/// </summary>
public sealed record RequestResult
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }

    public static RequestResult Ok() => new() { Success = true, Failure = FailureKind.None };
    public static RequestResult Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static RequestResult Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static RequestResult NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static RequestResult Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static RequestResult Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>Résultat d'une commande/lecture portant une valeur (la demande créée, la liste projetée…).</summary>
public sealed record RequestResult<T>
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }
    public T? Value { get; private init; }

    public static RequestResult<T> Ok(T value) =>
        new() { Success = true, Failure = FailureKind.None, Value = value };
    public static RequestResult<T> Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static RequestResult<T> Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static RequestResult<T> NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static RequestResult<T> Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static RequestResult<T> Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>
/// Statut DÉRIVÉ affiché dans le suivi et le tableau de bord (US-036 / US-002). « Overdue » n'est pas
/// un <see cref="DraftStatus"/> mais une dérivation serveur (Pending + échéance dépassée). Code EN
/// canonique ; libellé FR porté par la couche UI (mapping design-system, jamais recalculé localement).
/// </summary>
public enum DerivedDraftStatus
{
    Pending,
    Submitted,
    NoInputsIntended,
    CancelledByDataDoc,
    Overdue
}

/// <summary>Dérive le statut d'affichage d'un Draft à l'instant serveur donné (source de vérité BC-03).</summary>
public static class DraftStatusProjection
{
    public static DerivedDraftStatus Derive(DraftStatus status, Deadline deadline, DateTimeOffset now) =>
        status switch
        {
            DraftStatus.Pending when deadline.IsOverdue(now) => DerivedDraftStatus.Overdue,
            DraftStatus.Pending => DerivedDraftStatus.Pending,
            DraftStatus.Submitted => DerivedDraftStatus.Submitted,
            DraftStatus.NoInputsIntended => DerivedDraftStatus.NoInputsIntended,
            DraftStatus.CancelledByDataDoc => DerivedDraftStatus.CancelledByDataDoc,
            _ => DerivedDraftStatus.Pending
        };
}

/// <summary>
/// Dernier renvoi pour révision projeté vers le contributeur (US-034, R-AUDIT-04). Le feedback est déjà
/// neutralisé par le domaine (SEC-REQ-19) au moment du renvoi ; il n'est visible que par le contributeur
/// habilité de la Department (cloisonnement serveur). Sert à distinguer un Pending POST-renvoi d'un Pending
/// initial, et à afficher le motif dans la Draft Zone.
/// </summary>
public sealed record RevisionReturnView(
    DateTimeOffset AtUtc,
    string ByProfileId,
    string Feedback);

/// <summary>
/// Ligne du Request Centre côté Department (US-031). Ne contient QUE des données que la Department est
/// habilitée à voir : une demande hors périmètre n'est jamais matérialisée (R-INP-06). Libellés FR par l'UI.
/// </summary>
public sealed record RequestCentreItem(
    string RequestId,
    string DraftId,
    string Title,
    string Deliverable,
    string DepartmentCode,
    DerivedDraftStatus Status,
    DateTimeOffset SendBy,
    ConfidentialityLevel Classification,
    string? MissionId,
    // US-034 (R-AUDIT-04) : dernier renvoi pour révision (null si le Draft n'a jamais été renvoyé). Permet au
    // front d'afficher la bannière « Demande renvoyée pour révision » + le motif quand le Draft est ré-ouvert.
    RevisionReturnView? LastRevision = null,
    // US-032 (R-AUDIT-05) : contenu de travail sauvegardé (brouillon serveur) + sujets proposés, restitués à
    // la réouverture pour que le contributeur ne reparte pas de zéro.
    string? WorkingContent = null,
    IReadOnlyList<string>? ProposedTopics = null);

/// <summary>Accusé de réception d'une soumission (US-032) : référence claire et immédiate (RUX2).</summary>
public sealed record ContributionReceipt(
    string ContributionId,
    string DraftId,
    string RequestId,
    DateTimeOffset SubmittedAtUtc,
    bool Overdue);

/// <summary>
/// Ligne de suivi côté DataDoc/Coordinator (US-036) : une par Draft, dans le périmètre autorisé.
/// Statuts dérivés (dont « en retard »). Métadonnées et statut seulement (pas de contenu C2/C3).
/// </summary>
public sealed record TrackingItem(
    string RequestId,
    string DraftId,
    string Title,
    string DepartmentCode,
    DerivedDraftStatus Status,
    DateTimeOffset SendBy,
    ConfidentialityLevel Classification,
    string? MissionId,
    // US-036 (R-AUDIT-09) : progression de la demande = « n reçus / N ciblés », calculée sur les Departments
    // ciblées DANS LE PÉRIMÈTRE AUTORISÉ de l'utilisateur (jamais de fuite de cibles hors périmètre). « Reçu »
    // = Draft Submitted ou NoInputsIntended (la Direction a répondu). Répété sur chaque ligne de la demande.
    int Received = 0,
    int Target = 0);

/// <summary>
/// Élément du tableau de bord d'accueil « Mes tâches / demandes » (US-002). Agrège des tâches issues
/// de BC-03 (drafts/demandes) et de BC-09 (notifications), filtrées par droits. Aucun contenu sensible ;
/// seulement titre/statut/échéance autorisés.
/// </summary>
public sealed record DashboardTaskItem(
    string SourceId,
    string Title,
    string Origin,               // "InputRequest" | "Notification"
    string? DepartmentCode,
    DerivedDraftStatus? Status,  // null pour une tâche purement notification
    DateTimeOffset? DueUtc,
    bool Overdue,
    ConfidentialityLevel Classification);

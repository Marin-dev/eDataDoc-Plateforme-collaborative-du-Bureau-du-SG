using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>Nature d'un échec applicatif BC-06. Pilote le mapping HTTP.</summary>
public enum FailureKind
{
    None,
    Validation,   // entrée invalide → 422 + message de champ
    Forbidden,    // non autorisé (refus serveur) → 403 NEUTRE, sans fuite
    NotFound,     // ressource absente → refus neutre (indistinguable de « interdit », non-divulgation)
    Conflict,     // état incompatible (ex. archive déjà existante, report déjà publié) → 409
    Unavailable   // service indisponible → 503, état Erreur avec reprise
}

/// <summary>
/// Résultat d'une commande BC-06 (sans valeur). En cas d'échec, <see cref="Field"/>/<see cref="Message"/>
/// restent CÔTÉ SERVEUR pour la trace ; la couche HTTP renvoie un message neutre pour Forbidden/NotFound.
/// </summary>
public sealed record KnowledgeResult
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }

    public static KnowledgeResult Ok() => new() { Success = true, Failure = FailureKind.None };
    public static KnowledgeResult Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static KnowledgeResult Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static KnowledgeResult NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static KnowledgeResult Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static KnowledgeResult Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>Résultat d'une commande portant une valeur (ex. la décision capturée, la vue du Knowledge Centre).</summary>
public sealed record KnowledgeResult<T>
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }
    public T? Value { get; private init; }

    public static KnowledgeResult<T> Ok(T value) =>
        new() { Success = true, Failure = FailureKind.None, Value = value };
    public static KnowledgeResult<T> Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static KnowledgeResult<T> Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static KnowledgeResult<T> NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static KnowledgeResult<T> Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static KnowledgeResult<T> Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

// ============================================================================================
//  VUES DE LECTURE (DTO). Valeurs canoniques (enum/EN) ; les libellés FR sont portés par l'UI.
// ============================================================================================

/// <summary>Vue d'un Decision Record capturé (US-070). Affiche systématiquement auteur + date (R-DEC-01).</summary>
public sealed record DecisionRecordView(
    string DecisionRecordId,
    string MissionId,
    DecisionType Type,
    string Description,
    string? Owner,
    DateTimeOffset? DueDate,
    string CapturedBy,
    DateTimeOffset CapturedAt);

/// <summary>Vue d'un Mission Report (US-071/072). Métadonnées non nominatives + statut de publication.</summary>
public sealed record MissionReportView(
    string ReportId,
    string MissionId,
    ReportLifecycleState Lifecycle,
    PublicationStatus PublicationStatus,
    ConfidentialityLevel Confidentiality,
    bool IsEmpty,
    string? EventTitle,
    string? Country,
    string? Location,
    int PeopleCount,
    string? PublishedBy,
    DateTimeOffset? PublishedAt);

/// <summary>Vue d'une Archived Mission (US-073). Source of record immuable.</summary>
public sealed record ArchivedMissionView(
    string ArchiveId,
    string MissionId,
    ConfidentialityLevel Confidentiality,
    int FinalDocumentCount,
    string ArchivedBy,
    DateTimeOffset ArchivedAt,
    bool CalendarLinkRedirected,
    int RetentionYears);

/// <summary>Vue d'une entrée du Knowledge Centre (US-081/082). Ne matérialise que des entrées habilitées.</summary>
/// <param name="Body">
/// Contenu texte lisible de l'entrée (E5). ADDITIF/rétro-compatible (<c>null</c> = aperçu métadonnées seul). Porté
/// UNIQUEMENT dans la vue Consult d'une entrée habilitée (le parcours Browse ne le charge pas — projection légère) ;
/// le contenu texte servi au visualiseur passe par l'endpoint gardé <c>/content</c>. Inerte (échappé au sink de sortie).
/// </param>
public sealed record KnowledgeCentreEntryView(
    string EntryId,
    KnowledgeCategory Category,
    string Title,
    ConfidentialityLevel Confidentiality,
    string? Department,
    int ReuseCount,
    string? Body = null);

/// <summary>
/// Vue du parcours du Knowledge Centre (US-081) : entrées habilitées REGROUPÉES par catégorie. L'état Vide
/// (<see cref="IsEmpty"/>) déclenche une sortie côté UI (pas d'impasse).
/// </summary>
public sealed record KnowledgeCentreView(
    IReadOnlyDictionary<KnowledgeCategory, IReadOnlyList<KnowledgeCentreEntryView>> ByCategory,
    int TotalVisible,
    int Page = 1,
    int PageSize = KnowledgeCentreBrowseQuery.DefaultPageSize,
    bool HasMore = false)
{
    public bool IsEmpty => TotalVisible == 0;
}

/// <summary>Confirmation d'une réutilisation aboutie (US-082). Trace l'origine + le compteur incrémenté.</summary>
public sealed record ReuseConfirmation(string EntryId, string TargetMissionId, int NewReuseCount);

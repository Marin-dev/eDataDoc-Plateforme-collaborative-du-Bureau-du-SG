using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Application;

/// <summary>Nature d'un échec applicatif BC-02. Pilote le mapping HTTP.</summary>
public enum FailureKind
{
    None,
    Validation,   // entrée invalide → 422 + message de champ
    Forbidden,    // non autorisé (refus serveur) → 403 NEUTRE, sans fuite
    NotFound,     // ressource absente → refus neutre (indistinguable de « interdit », non-divulgation)
    Conflict,     // état incompatible (ex. workspace déjà existant pour l'engagement) → 409
    RateLimited,  // débit dépassé (SEC-REQ-27) → 429
    Unavailable   // service indisponible → 503, état Erreur avec reprise
}

/// <summary>
/// Résultat d'une commande BC-02 (sans valeur). En cas d'échec, <see cref="Field"/>/<see cref="Message"/>
/// restent CÔTÉ SERVEUR pour la trace ; la couche HTTP renvoie un message neutre pour Forbidden/NotFound.
/// </summary>
public sealed record MissionResult
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }

    public static MissionResult Ok() => new() { Success = true, Failure = FailureKind.None };
    public static MissionResult Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static MissionResult Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static MissionResult NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static MissionResult Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static MissionResult RateLimited() =>
        new() { Success = false, Failure = FailureKind.RateLimited, Message = "Trop de créations sur la période autorisée." };
    public static MissionResult Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>Résultat d'une commande portant une valeur (ex. la mission créée, la vue du workspace).</summary>
public sealed record MissionResult<T>
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }
    public T? Value { get; private init; }

    public static MissionResult<T> Ok(T value) =>
        new() { Success = true, Failure = FailureKind.None, Value = value };
    public static MissionResult<T> Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static MissionResult<T> Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static MissionResult<T> NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static MissionResult<T> Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static MissionResult<T> RateLimited() =>
        new() { Success = false, Failure = FailureKind.RateLimited, Message = "Trop de créations sur la période autorisée." };
    public static MissionResult<T> Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>Vue de lecture d'un matériau de logistique (US-022). Ne contient QUE des items habilités pour le profil.</summary>
public sealed record LogisticsItemView(
    string LogisticsItemId,
    LogisticsType Type,
    LogisticsDomain Domain,
    string Label,
    ConfidentialityLevel Classification,
    string? AttachedFileName);

/// <summary>
/// Vue de lecture de l'espace de mission (US-021). Ne matérialise que les données que le profil peut voir.
/// Les libellés FR sont portés par l'UI ; ici les valeurs canoniques (enum/EN).
/// </summary>
public sealed record MissionWorkspaceView(
    string MissionId,
    string EngagementId,
    MissionLifecycleStatus Status,
    ConfidentialityLevel Confidentiality,
    int MeetingCount,
    int InputRequestCount,
    bool HasPackage,
    MissionReportState ReportState,
    bool IsEmpty,
    IReadOnlyList<LogisticsItemView> Logistics);

/// <summary>Vue « mission prête à consulter » côté SG (US-060). N'apparaît que si package livré + faisant foi.</summary>
public sealed record ReadyMissionView(
    string MissionId,
    ConfidentialityLevel Confidentiality,
    MissionLifecycleStatus Status,
    IReadOnlyList<string> FinalDocumentRefs);

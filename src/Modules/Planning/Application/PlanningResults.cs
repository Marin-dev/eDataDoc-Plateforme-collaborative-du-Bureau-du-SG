using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>Nature d'un échec applicatif. Pilote le mapping HTTP (403 neutre / 422 / 404 / 503).</summary>
public enum FailureKind
{
    None,
    Validation,   // entrée invalide (US-011/012/023) → 422 + message de champ
    Forbidden,    // non autorisé (refus serveur) → 403 NEUTRE, sans fuite
    NotFound,     // ressource absente → refus neutre (indistinguable de « interdit », non-divulgation)
    Unavailable   // service indisponible → 503, état Erreur avec reprise
}

/// <summary>
/// Résultat d'une commande BC-01. En cas d'échec, <see cref="Field"/>/<see cref="Message"/> restent
/// CÔTÉ SERVEUR pour la trace ; la couche HTTP renvoie un message neutre pour <see cref="FailureKind.Forbidden"/>
/// et <see cref="FailureKind.NotFound"/> (non-divulgation, R-ENG-03).
/// </summary>
public sealed record PlanningResult
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }

    public static PlanningResult Ok() => new() { Success = true, Failure = FailureKind.None };

    public static PlanningResult Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };

    public static PlanningResult Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };

    public static PlanningResult NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };

    public static PlanningResult Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>Résultat d'une commande portant une valeur (ex. l'engagement créé, la décision tracée).</summary>
public sealed record PlanningResult<T>
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }
    public T? Value { get; private init; }

    public static PlanningResult<T> Ok(T value) =>
        new() { Success = true, Failure = FailureKind.None, Value = value };

    public static PlanningResult<T> Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };

    public static PlanningResult<T> Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };

    public static PlanningResult<T> NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };

    public static PlanningResult<T> Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>
/// Vue de lecture d'un engagement pour le calendrier (US-010). Ne contient QUE des données que le
/// profil est habilité à voir : un engagement hors périmètre n'est jamais matérialisé dans une vue.
/// Libellés FR portés par la couche UI ; ici les valeurs canoniques (EN/enum).
/// </summary>
public sealed record EngagementCalendarItem(
    string EngagementId,
    string Title,
    EngagementType Type,
    DateTimeOffset Start,
    DateTimeOffset End,
    DecisionStatus DecisionStatus,
    ConfidentialityLevel Confidentiality,
    int MeetingCount);

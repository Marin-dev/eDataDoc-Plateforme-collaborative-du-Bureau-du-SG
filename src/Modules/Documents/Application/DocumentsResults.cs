using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>Nature d'un échec applicatif. Pilote le mapping HTTP (403 neutre / 422 / 404 / 409 / 503).</summary>
public enum FailureKind
{
    None,
    Validation,   // entrée invalide → 422 + message de champ
    Forbidden,    // non autorisé (refus serveur) → 403 NEUTRE, sans fuite
    NotFound,     // ressource absente ou hors périmètre → refus neutre (non-divulgation)
    Conflict,     // transition d'état interdite (version figée, double SoT) → 409 / message actionnable
    Unavailable   // service indisponible → 503, état Erreur avec reprise
}

/// <summary>
/// Résultat d'une commande BC-04 sans valeur. En cas d'échec, <see cref="Field"/>/<see cref="Message"/>
/// restent CÔTÉ SERVEUR ; la couche HTTP renvoie un message neutre pour Forbidden/NotFound (non-divulgation).
/// </summary>
public sealed record DocumentResult
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }

    public static DocumentResult Ok() => new() { Success = true, Failure = FailureKind.None };
    public static DocumentResult Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static DocumentResult Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static DocumentResult NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static DocumentResult Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static DocumentResult Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>Résultat d'une commande/lecture portant une valeur (le document produit, la vue projetée…).</summary>
public sealed record DocumentResult<T>
{
    public bool Success { get; private init; }
    public FailureKind Failure { get; private init; }
    public string? Field { get; private init; }
    public string? Message { get; private init; }
    public T? Value { get; private init; }

    public static DocumentResult<T> Ok(T value) =>
        new() { Success = true, Failure = FailureKind.None, Value = value };
    public static DocumentResult<T> Invalid(string field, string message) =>
        new() { Success = false, Failure = FailureKind.Validation, Field = field, Message = message };
    public static DocumentResult<T> Forbidden(string message = "Action non autorisée.") =>
        new() { Success = false, Failure = FailureKind.Forbidden, Message = message };
    public static DocumentResult<T> NotFound() =>
        new() { Success = false, Failure = FailureKind.NotFound, Message = "Ressource introuvable." };
    public static DocumentResult<T> Conflict(string message) =>
        new() { Success = false, Failure = FailureKind.Conflict, Message = message };
    public static DocumentResult<T> Unavailable() =>
        new() { Success = false, Failure = FailureKind.Unavailable, Message = "Service indisponible." };
}

/// <summary>
/// Option de Contribution retenable à la consolidation (US-040). Ne contient QUE des Contributions
/// <c>Submitted</c> ET <c>SelectableForAssembly</c> (R-CON-03) du périmètre autorisé. Libellés FR par l'UI.
/// </summary>
public sealed record ContributionOption(
    string ContributionId,
    string DepartmentCode,
    DocumentType? DeliverableType,
    string? DeliverableLabel,
    ConfidentialityLevel Classification);

/// <summary>
/// État du badge « Version faisant foi » (US-043 / US-061). Jamais la couleur seule (R3) : la couche UI
/// double toujours d'un libellé + icône. Code EN canonique ; libellé FR porté par le design-system.
/// </summary>
public enum SourceOfTruthBadgeState
{
    /// <summary>Aucune version faisant foi (état Vide).</summary>
    None,

    /// <summary>Version faisant foi ET signée : autorité pleine (« Version faisant foi » / Source of Truth).</summary>
    SourceOfTruth,

    /// <summary>Version faisant foi mais non encore approuvée (« en attente d'approbation »).</summary>
    PendingApproval,

    /// <summary>Version antérieure / non courante : jamais présentée comme finale (US-061 abuse).</summary>
    Superseded
}

/// <summary>
/// Vue d'une version d'un Final Document (US-043 / US-061). Le badge est CALCULÉ CÔTÉ SERVEUR : le client
/// ne recompute jamais l'autorité (SEC-REQ-22). Aucune donnée sensible dans le marqueur lui-même.
/// </summary>
public sealed record FinalDocumentVersionView(
    string FinalDocId,
    string VersionId,
    int Ordinal,
    string MissionId,
    DocumentType Type,
    Grouping Grouping,
    DocumentOrigin Origin,
    ConfidentialityLevel Classification,
    bool IsCurrentSourceOfTruth,
    bool IsFrozen,
    bool IsSigned,
    SourceOfTruthBadgeState Badge,
    int SourceContributionCount,
    // US-046 (DEC-0109) : lien/chemin fichier de la version (stocké tel quel) ou null. Rendu en lien
    // ouvrable sûr par le front (neutralisation au sink, rel="noopener noreferrer"). Renvoyé UNIQUEMENT
    // dans le périmètre autorisé (cette vue n'est produite qu'après la garde de lecture serveur, US-003).
    string? SourceFileLink = null);

/// <summary>
/// Descripteur de CONTENU d'une version de Final Document (ADR-039) : identité + classification + les
/// identités des Contributions sources dans l'ordre d'assemblage. Produit DERRIÈRE la garde de lecture
/// (<see cref="FinalDocumentConsultationReader.GetAssembledContent"/>) ; le host compose le TEXTE réel des
/// sources (lecture BC-03) pour servir un flux de rendu in-app — aucun contenu transporté par ce read model
/// (identités seules, aucune fuite si le lecteur n'est pas habilité : la garde a déjà refusé en amont).
/// </summary>
public sealed record AssembledContentDescriptor(
    string FinalDocId,
    string VersionId,
    int Ordinal,
    string MissionId,
    ConfidentialityLevel Classification,
    IReadOnlyList<string> SourceContributionIds);

/// <summary>Accusé de production d'un Final Document (assemblage US-041 / upload US-042).</summary>
public sealed record FinalDocumentReceipt(
    string FinalDocId,
    string VersionId,
    int Ordinal,
    DocumentType Type,
    Grouping Grouping,
    DocumentOrigin Origin,
    bool IsCurrentSourceOfTruth,
    ConfidentialityLevel Classification,
    // US-046 : lien/chemin fichier accepté (stocké tel quel) ou null, pour affichage immédiat en lien ouvrable sûr.
    string? SourceFileLink = null);

/// <summary>Projection de la version faisant foi d'un Final Document au niveau badge (US-043 workspace, US-061 mobile).</summary>
public static class SourceOfTruthBadge
{
    /// <summary>Calcule l'état de badge d'une version donnée (serveur = source de vérité, SEC-REQ-22).</summary>
    public static SourceOfTruthBadgeState For(DocumentVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        if (!version.IsCurrentSourceOfTruth)
            return SourceOfTruthBadgeState.Superseded;
        return version.IsSigned ? SourceOfTruthBadgeState.SourceOfTruth : SourceOfTruthBadgeState.PendingApproval;
    }
}

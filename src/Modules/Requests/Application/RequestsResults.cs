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

    /// <summary>
    /// Propage un échec déjà décidé (garde partagée — ADR-039) sans valeur. <see cref="FailureKind.None"/>
    /// n'est pas un échec valide ici (une garde franchie ne passe pas par ce chemin) → traité en 503 défensif.
    /// </summary>
    public static RequestResult<T> From(FailureKind failure) => failure switch
    {
        FailureKind.Forbidden => Forbidden(),
        FailureKind.NotFound => NotFound(),
        FailureKind.Unavailable => Unavailable(),
        FailureKind.Conflict => Conflict("Conflit d'état."),
        FailureKind.Validation => Invalid("(global)", "Entrée invalide."),
        _ => Unavailable(),
    };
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
    IReadOnlyList<string>? ProposedTopics = null,
    // US-039 (R-COHSWEEP-01) : verdict de la porte de révision #1 de la contribution ACTIVE du Draft, projeté
    // dans le read model de suivi. `Validated` = la contribution soumise a été RETENUE pour l'assemblage (le
    // front rend « Validée (retenue pour l'assemblage) » et retire « Renvoyer en révision »). Null quand le
    // Draft n'a aucune contribution matérialisée (Pending initial, NoInputs, annulé). Le verdict est LU depuis
    // la contribution (Contribution.ReviewStatus) — jamais recalculé (ContributionReviewService reste juge).
    ContributionReviewStatus? ReviewStatus = null);

/// <summary>
/// Élément de la FILE DE RÉVISION #1 côté DataDoc (US-039) : une contribution reçue (Draft
/// <see cref="DraftStatus.Submitted"/>) en attente de la décision de révision, ou déjà validée. Ne porte
/// QUE ce que le DataDoc habilité peut voir (cloisonnement serveur). Le contenu est un APERÇU texte inerte
/// (neutralisé au stockage, échappé au sink d'affichage — ADR-013) ; aucun oracle hors périmètre. Libellés
/// FR portés par l'UI (le domaine reste EN canonique).
/// </summary>
public sealed record ContributionReviewItem(
    string RequestId,
    string DraftId,
    string ContributionId,
    string DepartmentCode,
    string Deliverable,
    string Title,
    ConfidentialityLevel Classification,
    DateTimeOffset SubmittedAtUtc,
    /// <summary>Verdict de la porte #1 : <c>PendingReview</c> (à décider) ou <c>Validated</c> (déjà validée).</summary>
    ContributionReviewStatus ReviewStatus,
    /// <summary>Aperçu texte INERTE du contenu soumis (échappé au sink d'affichage) — jamais de HTML actif.</summary>
    string ContentPreview,
    /// <summary>US-046 : lien/chemin fichier source (stocké tel quel) ou null. Rendu en lien ouvrable sûr par le front.</summary>
    string? SourceFileLink,
    string? MissionId);

/// <summary>
/// Métadonnées d'une pièce jointe (US-032) projetées dans l'APERÇU de contrôle (US-094 / ADR-034). NE PORTE
/// QUE le nom, le type MIME et la taille : la référence de stockage interne <c>AttachmentRef.ContentRef</c>
/// n'est <b>JAMAIS</b> exposée (non validée par la liste blanche US-046 — ADR-034 §Contrainte de sécurité).
/// Le rendu binaire in-app d'une pièce jointe est HORS scope MVP (Niveau 2, post-MVP — ADR-034).
/// </summary>
public sealed record PreviewAttachment(
    string Filename,
    string ContentType,
    long SizeBytes);

/// <summary>
/// Read model d'APERÇU d'une contribution INDIVIDUELLE au moment du contrôle (US-094 / ADR-034, grain
/// contribution — distinct du conteneur <see cref="StructuredPreviewReader"/> clé par version consolidée,
/// inexistante avant l'assemblage). Calculé CÔTÉ SERVEUR par <see cref="ContributionReviewService.GetContributionPreview"/>,
/// derrière les MÊMES gardes que la file de révision (P03 habilité + cloisonnement Department). Ne porte QUE
/// ce que le DataDoc habilité peut voir (aucun oracle hors périmètre).
///
/// Sécurité (ADR-034) : <see cref="FullContent"/> est le texte inline DÉJÀ neutralisé au stockage (SEC-REQ-19),
/// transporté INERTE et échappé AU SINK d'affichage (ADR-013) — aucun HTML actif. <see cref="Attachments"/> ne
/// porte que des métadonnées (jamais <c>ContentRef</c>). <see cref="SourceFileLink"/> est le seul lien affichable
/// (US-046, schéma en liste blanche). Aucun flux binaire / appel externe (résidence des données G0 q8).
/// </summary>
public sealed record ContributionPreview(
    string ContributionId,
    string DepartmentCode,
    ConfidentialityLevel Classification,
    /// <summary>Texte INTÉGRAL de la contribution, neutralisé au stockage — échappé au sink d'affichage (ADR-013).</summary>
    string FullContent,
    /// <summary>Métadonnées des pièces jointes (nom, type, taille). Jamais de <c>ContentRef</c> ni de contenu binaire.</summary>
    IReadOnlyList<PreviewAttachment> Attachments,
    /// <summary>US-046 : lien/chemin fichier source (liste blanche) ou null. Seul lien affichable — jamais <c>ContentRef</c>.</summary>
    string? SourceFileLink);

/// <summary>Accusé de réception d'une soumission (US-032) : référence claire et immédiate (RUX2).</summary>
public sealed record ContributionReceipt(
    string ContributionId,
    string DraftId,
    string RequestId,
    DateTimeOffset SubmittedAtUtc,
    bool Overdue,
    // US-046 (DEC-0109) : lien/chemin fichier accepté (stocké tel quel) ou null. Rendu en lien ouvrable
    // sûr par le front (neutralisation au sink, rel="noopener noreferrer").
    string? SourceFileLink = null);

/// <summary>
/// Métadonnées d'une pièce jointe projetées dans l'aperçu de contribution (ADR-039). NE PORTE QUE le nom,
/// le type MIME et la taille : la référence de stockage interne <c>AttachmentRef.ContentRef</c> n'est
/// <b>JAMAIS</b> exposée. <see cref="IsPreviewable"/> = les octets réels sont stockés (le visualiseur E4
/// peut les afficher) ; <see cref="PreviewContentUri"/> = URI relative GARDÉE où lire ces octets (jamais
/// <c>ContentRef</c>), ou <c>null</c> si aucun contenu n'est stocké (métadonnées seules).
/// </summary>
public sealed record PreviewAttachment(
    string Filename,
    string ContentType,
    long SizeBytes,
    bool IsPreviewable,
    string? PreviewContentUri);

/// <summary>
/// Read model d'APERÇU d'une contribution (ADR-039) : le texte intégral inline (déjà neutralisé au
/// stockage, échappé AU SINK d'affichage — ADR-013) et la liste des pièces jointes AVEC un indicateur de
/// contenu prévisualisable + son URI gardée. Calculé CÔTÉ SERVEUR par
/// <see cref="ContributionContentReader.GetPreview"/>, derrière une garde d'accès (rôle habilité +
/// cloisonnement Department). Ne porte QUE ce que le rôle habilité peut voir (aucun oracle hors périmètre)
/// et JAMAIS de <c>ContentRef</c>.
/// </summary>
public sealed record ContributionPreview(
    string ContributionId,
    string DepartmentCode,
    ConfidentialityLevel Classification,
    /// <summary>Texte INTÉGRAL de la contribution, neutralisé au stockage — échappé au sink d'affichage (ADR-013).</summary>
    string FullContent,
    /// <summary>Métadonnées + indicateur/URI de contenu prévisualisable des pièces jointes (jamais <c>ContentRef</c>).</summary>
    IReadOnlyList<PreviewAttachment> Attachments);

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
    int Target = 0,
    // US-039 (R-COHSWEEP-01) : verdict de la porte de révision #1 de la contribution ACTIVE du Draft, projeté
    // dans le suivi. `Validated` = contribution retenue pour l'assemblage → le front rend « Validée (retenue
    // pour l'assemblage) » et n'offre plus « Renvoyer en révision ». Null quand aucune contribution n'est
    // matérialisée (Pending, NoInputs, annulé). LU depuis Contribution.ReviewStatus — jamais recalculé ici.
    ContributionReviewStatus? ReviewStatus = null);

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
    ConfidentialityLevel Classification,
    // US-007 : nature fine de la tâche (routage front sans re-décision d'accès). Pour Source 1 =
    // "InputRequest" ; pour Source 2 = le Kind porté par la notification ("SignOffPending" |
    // "EngagementDecision" | …). Avec MissionId, permet de router vers l'écran exact (sign-off →
    // SignOffPanel, invitation → décision d'engagement) sans cul-de-sac (US-008). Additif.
    string? Kind = null,
    string? MissionId = null);

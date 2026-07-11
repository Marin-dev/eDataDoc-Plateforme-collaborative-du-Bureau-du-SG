using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Requests.Domain;

/// <summary>
/// Verdict de la PORTE DE RÉVISION #1 (US-039) porté par une <see cref="Contribution"/>. Ensemble FERMÉ
/// (code EN canonique — convention bilingue DEC-0021). Une contribution reçue est d'abord
/// <see cref="PendingReview"/> : elle N'EST PAS sélectionnable pour l'assemblage tant qu'un DataDoc (P03)
/// habilité ne l'a pas <see cref="Validated"/> (R-CON-03). Le renvoi (US-034) remet le Draft en Pending et
/// invalide la contribution (retour implicite à <see cref="PendingReview"/> côté nouvelle soumission).
/// </summary>
public enum ContributionReviewStatus
{
    /// <summary>Reçue, EN ATTENTE de la décision de révision du DataDoc (US-039). Non sélectionnable (R-CON-03).</summary>
    PendingReview,

    /// <summary>VALIDÉE par un DataDoc habilité (US-039) : devient sélectionnable pour l'assemblage (R-CON-03).</summary>
    Validated
}

/// <summary>
/// Référence à une pièce jointe d'une contribution (fichier Office, graphique). La pièce n'est
/// matérialisée qu'après contrôle antimalware et de conformité (SEC-REQ-20, AB-07) réalisé par la
/// couche application AVANT création de la Contribution. Elle hérite du niveau de la demande.
/// </summary>
/// <remarks>
/// US-094 / ADR-034 — <see cref="SizeBytes"/> est ADDITIF (paramètre positionnel à défaut <c>0</c>) : il
/// porte la taille du fichier telle que soumise (<c>IncomingAttachment.SizeBytes</c>) au moment de la
/// soumission, pour l'APERÇU de contrôle (métadonnées de pièce jointe). Défaut <c>0</c> en réhydratation
/// d'un état antérieur au champ (rétro-compatibilité des stores in-memory).
/// ADR-039 (POC content store) — <see cref="HasStoredContent"/> est également ADDITIF (défaut <c>false</c>,
/// rétro-compatible). Il marque une pièce jointe dont les OCTETS ont réellement été persistés dans le content
/// store à la soumission (NonProduction) : le front (visualiseur E4) sait alors qu'un contenu prévisualisable
/// existe. <see cref="ContentRef"/> reste une référence de STOCKAGE INTERNE, NON validée par la liste blanche
/// US-046 : elle n'est JAMAIS exposée en lien cliquable ni surfacée par le read model d'aperçu — l'adressage de
/// lecture des octets se fait par identité de contribution + index de pièce jointe, derrière une garde d'accès
/// serveur (ADR-034 §Contrainte de sécurité + ADR-039).
/// </remarks>
public sealed record AttachmentRef(
    string Filename,
    string ContentType,
    string ContentRef,
    ConfidentialityLevel Classification,
    long SizeBytes = 0,
    bool HasStoredContent = false);

/// <summary>
/// Aggregate Root <c>Contribution</c> (Inputs Received item — domain-model.md §BC-03).
/// Invariants : R-CON-01 (n'existe QUE depuis un Draft passé <see cref="DraftStatus.Submitted"/>),
/// R-CON-02 (un reset du Draft invalide sa sélectabilité), R-CON-03 (seules les Contributions
/// Submitted ET sélectionnables sont consommables par BC-04). Référence les autres agrégats par
/// identité seule (DraftId, RequestId, Department).
/// </summary>
public sealed class Contribution
{
    private readonly List<AttachmentRef> _attachments = new();

    public ContributionId Id { get; }
    public DraftId DraftId { get; }
    public RequestId RequestId { get; }
    public Department Department { get; }

    /// <summary>Référence du contenu soumis (texte inline neutralisé ou document déposé dans M365/SharePoint).</summary>
    public string SubmittedContentRef { get; }

    /// <summary>Niveau hérité de l'InputRequest (US-032) : les pièces jointes portent le même niveau.</summary>
    public ConfidentialityLevel Classification { get; }

    public DateTimeOffset SubmittedAtUtc { get; }

    /// <summary>
    /// Sélectionnable pour l'assemblage (R-CON-02/03). <b>Faux à la soumission</b> (US-039, porte de révision #1) :
    /// une contribution reçue N'EST sélectionnable qu'APRÈS <see cref="ValidateForAssembly"/> par un DataDoc.
    /// Invalidée par un reset (US-034) ou une annulation (US-035).
    /// </summary>
    public bool SelectableForAssembly { get; private set; }

    /// <summary>
    /// Verdict de la porte de révision #1 (US-039) : <see cref="ContributionReviewStatus.PendingReview"/> à la
    /// réception, <see cref="ContributionReviewStatus.Validated"/> après validation par un DataDoc habilité.
    /// </summary>
    public ContributionReviewStatus ReviewStatus { get; private set; }

    /// <summary>Profil DataDoc ayant validé la contribution (US-039, traçabilité), ou <c>null</c> si non encore validée.</summary>
    public string? ValidatedByProfileId { get; private set; }

    /// <summary>Horodatage SERVEUR de la validation (US-039, SEC-REQ-17), ou <c>null</c> si non encore validée.</summary>
    public DateTimeOffset? ValidatedAtUtc { get; private set; }

    /// <summary>
    /// Lien/chemin de fichier source OPTIONNEL (US-046 / DEC-0109) : chemin local en dev
    /// (<c>\\…</c> / <c>file:///…</c>), URL SharePoint en prod (<c>https://…</c>). <b>Stocké tel quel</b>
    /// (aucune réécriture serveur) après validation du schéma par la couche application (liste blanche,
    /// rejet de <c>javascript:</c>&amp;co). Informatif : le MVP ne récupère ni ne rend le contenu pointé.
    /// Suit la version (une nouvelle contribution/version porte son propre lien). Null = aucun lien.
    /// </summary>
    public string? SourceFileLink { get; }

    public IReadOnlyList<AttachmentRef> Attachments => _attachments;

    private Contribution(
        ContributionId id, DraftId draftId, RequestId requestId, Department department,
        string submittedContentRef, ConfidentialityLevel classification, DateTimeOffset submittedAtUtc,
        bool selectableForAssembly, string? sourceFileLink,
        ContributionReviewStatus reviewStatus, string? validatedByProfileId, DateTimeOffset? validatedAtUtc)
    {
        Id = id;
        DraftId = draftId;
        RequestId = requestId;
        Department = department;
        SubmittedContentRef = submittedContentRef;
        Classification = classification;
        SubmittedAtUtc = submittedAtUtc;
        SelectableForAssembly = selectableForAssembly;
        SourceFileLink = sourceFileLink;
        ReviewStatus = reviewStatus;
        ValidatedByProfileId = validatedByProfileId;
        ValidatedAtUtc = validatedAtUtc;
    }

    /// <summary>
    /// Crée une Contribution à la soumission d'un Draft (R-CON-01). <b>Non sélectionnable et
    /// <see cref="ContributionReviewStatus.PendingReview"/> par défaut</b> (US-039, porte de révision #1) :
    /// elle ne devient sélectionnable qu'après <see cref="ValidateForAssembly"/> par un DataDoc habilité. Le
    /// contenu texte est déjà neutralisé, les pièces jointes déjà contrôlées (SEC-REQ-20) par le service.
    /// </summary>
    public static Contribution Submit(
        ContributionId id, DraftId draftId, RequestId requestId, Department department,
        string submittedContentRef, ConfidentialityLevel classification, DateTimeOffset submittedAtUtc,
        IEnumerable<AttachmentRef>? attachments = null, string? sourceFileLink = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(draftId);
        ArgumentNullException.ThrowIfNull(requestId);
        ArgumentNullException.ThrowIfNull(department);
        if (string.IsNullOrWhiteSpace(submittedContentRef))
            throw new RequestsValidationException("content", "La contribution doit porter un contenu ou un fichier.");

        var contribution = new Contribution(
            id, draftId, requestId, department, submittedContentRef, classification, submittedAtUtc,
            selectableForAssembly: false, sourceFileLink,
            reviewStatus: ContributionReviewStatus.PendingReview, validatedByProfileId: null, validatedAtUtc: null);
        if (attachments is not null)
            contribution._attachments.AddRange(attachments);
        return contribution;
    }

    /// <summary>Reconstruit une Contribution depuis un état persisté (clone / historique).</summary>
    public static Contribution Rehydrate(
        ContributionId id, DraftId draftId, RequestId requestId, Department department,
        string submittedContentRef, ConfidentialityLevel classification, DateTimeOffset submittedAtUtc,
        bool selectableForAssembly, IEnumerable<AttachmentRef> attachments, string? sourceFileLink = null,
        ContributionReviewStatus reviewStatus = ContributionReviewStatus.PendingReview,
        string? validatedByProfileId = null, DateTimeOffset? validatedAtUtc = null)
    {
        var contribution = new Contribution(
            id, draftId, requestId, department, submittedContentRef, classification, submittedAtUtc,
            selectableForAssembly, sourceFileLink, reviewStatus, validatedByProfileId, validatedAtUtc);
        contribution._attachments.AddRange(attachments ?? Enumerable.Empty<AttachmentRef>());
        return contribution;
    }

    /// <summary>
    /// VALIDE la contribution à la porte de révision #1 (US-039) : elle devient sélectionnable pour
    /// l'assemblage (R-CON-03) et mémorise QUI/QUAND (traçabilité serveur). La validation est EXCLUSIVE du
    /// renvoi (US-034) et n'est possible qu'une fois : re-valider une contribution déjà validée est refusé.
    /// L'autorisation (rôle DataDoc) et l'état du Draft (Submitted) sont vérifiés par la couche application.
    /// </summary>
    public void ValidateForAssembly(string byProfileId, DateTimeOffset atUtc)
    {
        if (ReviewStatus == ContributionReviewStatus.Validated)
            throw new RequestsValidationException("ReviewStatus", "La contribution est déjà validée.");
        ReviewStatus = ContributionReviewStatus.Validated;
        SelectableForAssembly = true;
        ValidatedByProfileId = byProfileId;
        ValidatedAtUtc = atUtc;
    }

    /// <summary>
    /// Retire la sélectabilité pour l'assemblage (R-CON-02) sans détruire la Contribution : appelée
    /// lors d'un reset (US-034) ou d'une annulation (US-035). Le verdict de révision retombe à
    /// <see cref="ContributionReviewStatus.PendingReview"/> (une validation antérieure est annulée).
    /// L'historique reste consultable.
    /// </summary>
    public void InvalidateForAssembly()
    {
        SelectableForAssembly = false;
        ReviewStatus = ContributionReviewStatus.PendingReview;
        ValidatedByProfileId = null;
        ValidatedAtUtc = null;
    }
}

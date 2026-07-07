using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Requests.Domain;

/// <summary>
/// Référence à une pièce jointe d'une contribution (fichier Office, graphique). La pièce n'est
/// matérialisée qu'après contrôle antimalware et de conformité (SEC-REQ-20, AB-07) réalisé par la
/// couche application AVANT création de la Contribution. Elle hérite du niveau de la demande.
/// </summary>
public sealed record AttachmentRef(
    string Filename,
    string ContentType,
    string ContentRef,
    ConfidentialityLevel Classification);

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

    /// <summary>Sélectionnable pour l'assemblage (R-CON-02/03). Invalidée par un reset ou une annulation.</summary>
    public bool SelectableForAssembly { get; private set; }

    public IReadOnlyList<AttachmentRef> Attachments => _attachments;

    private Contribution(
        ContributionId id, DraftId draftId, RequestId requestId, Department department,
        string submittedContentRef, ConfidentialityLevel classification, DateTimeOffset submittedAtUtc,
        bool selectableForAssembly)
    {
        Id = id;
        DraftId = draftId;
        RequestId = requestId;
        Department = department;
        SubmittedContentRef = submittedContentRef;
        Classification = classification;
        SubmittedAtUtc = submittedAtUtc;
        SelectableForAssembly = selectableForAssembly;
    }

    /// <summary>
    /// Crée une Contribution à la soumission d'un Draft (R-CON-01). Sélectionnable par défaut ; le
    /// contenu texte est déjà neutralisé, les pièces jointes déjà contrôlées (SEC-REQ-20) par le service.
    /// </summary>
    public static Contribution Submit(
        ContributionId id, DraftId draftId, RequestId requestId, Department department,
        string submittedContentRef, ConfidentialityLevel classification, DateTimeOffset submittedAtUtc,
        IEnumerable<AttachmentRef>? attachments = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(draftId);
        ArgumentNullException.ThrowIfNull(requestId);
        ArgumentNullException.ThrowIfNull(department);
        if (string.IsNullOrWhiteSpace(submittedContentRef))
            throw new RequestsValidationException("content", "La contribution doit porter un contenu ou un fichier.");

        var contribution = new Contribution(
            id, draftId, requestId, department, submittedContentRef, classification, submittedAtUtc,
            selectableForAssembly: true);
        if (attachments is not null)
            contribution._attachments.AddRange(attachments);
        return contribution;
    }

    /// <summary>Reconstruit une Contribution depuis un état persisté (clone / historique).</summary>
    public static Contribution Rehydrate(
        ContributionId id, DraftId draftId, RequestId requestId, Department department,
        string submittedContentRef, ConfidentialityLevel classification, DateTimeOffset submittedAtUtc,
        bool selectableForAssembly, IEnumerable<AttachmentRef> attachments)
    {
        var contribution = new Contribution(
            id, draftId, requestId, department, submittedContentRef, classification, submittedAtUtc,
            selectableForAssembly);
        contribution._attachments.AddRange(attachments ?? Enumerable.Empty<AttachmentRef>());
        return contribution;
    }

    /// <summary>
    /// Retire la sélectabilité pour l'assemblage (R-CON-02) sans détruire la Contribution : appelée
    /// lors d'un reset (US-034) ou d'une annulation (US-035). L'historique reste consultable.
    /// </summary>
    public void InvalidateForAssembly() => SelectableForAssembly = false;
}

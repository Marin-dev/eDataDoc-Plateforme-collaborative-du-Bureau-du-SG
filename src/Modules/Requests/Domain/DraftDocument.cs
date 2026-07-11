using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Requests.Domain;

/// <summary>
/// Trace immuable d'un renvoi pour révision (R-INP-05, US-034) : conserve QUI a demandé la révision,
/// QUAND (horodatage serveur) et le FEEDBACK neutralisé. L'historique n'est jamais écrasé.
/// </summary>
public sealed record RevisionFeedback(DateTimeOffset AtUtc, string ByProfileId, string Feedback);

/// <summary>
/// Entité <c>DraftDocument</c> interne à l'agrégat <see cref="InputRequest"/> (domain-model.md §BC-03).
/// Un Draft par Department ciblée (R-INP-02). Il porte sa propre machine à états <see cref="DraftStatus"/>
/// et en protège les transitions (Pending → Submitted / NoInputsIntended / CancelledByDataDoc ;
/// Submitted → Pending (reset, R-INP-05) / CancelledByDataDoc). La création de <see cref="Contribution"/>
/// (R-CON-01) est orchestrée par la couche application au passage Pending → Submitted.
/// </summary>
public sealed class DraftDocument
{
    public const int MaxProposedTopics = 5;

    private readonly List<string> _proposedTopics = new();
    private readonly List<RevisionFeedback> _revisionHistory = new();

    public DraftId Id { get; }

    /// <summary>Department destinataire (cloisonnement R-ACC-03 / R-INP-06 : elle seule agit sur ce Draft).</summary>
    public Department Department { get; }

    /// <summary>Libellé du deliverable attendu (neutralisé). Sert au nom de fichier <c>DIR.deliverable.DOCX</c>.</summary>
    public string Deliverable { get; }

    public DraftStatus Status { get; private set; }

    /// <summary>Sujets proposés (briefing notes / talking points), bornés à <see cref="MaxProposedTopics"/> (US-032).</summary>
    public IReadOnlyList<string> ProposedTopics => _proposedTopics;

    /// <summary>
    /// Brouillon serveur (US-032, R-AUDIT-05) : contenu de travail sauvegardé SANS soumission (le Draft
    /// reste <see cref="DraftStatus.Pending"/>, aucune <see cref="Contribution"/> créée). Neutralisé au
    /// moment de la sauvegarde (SEC-REQ-19). Restitué au contributeur à la réouverture.
    /// </summary>
    public string? WorkingContent { get; private set; }

    /// <summary>Historique des renvois pour révision (append-only, R-INP-05).</summary>
    public IReadOnlyList<RevisionFeedback> RevisionHistory => _revisionHistory;

    /// <summary>Dernier renvoi pour révision (le plus récent), ou <c>null</c> si le Draft n'a jamais été renvoyé (US-034).</summary>
    public RevisionFeedback? LastRevision => _revisionHistory.Count > 0 ? _revisionHistory[^1] : null;

    private DraftDocument(DraftId id, Department department, string deliverable, DraftStatus status)
    {
        Id = id;
        Department = department;
        Deliverable = deliverable;
        Status = status;
    }

    /// <summary>Crée un Draft neuf en <see cref="DraftStatus.Pending"/> (généré à la création de la demande — R-INP-02).</summary>
    public static DraftDocument CreatePending(DraftId id, Department department, string deliverable)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(department);
        return new DraftDocument(id, department, deliverable, DraftStatus.Pending);
    }

    /// <summary>Reconstruit un Draft depuis un état persisté déjà validé (clone / rehydratation).</summary>
    public static DraftDocument Rehydrate(
        DraftId id, Department department, string deliverable, DraftStatus status,
        IEnumerable<string> proposedTopics, IEnumerable<RevisionFeedback> revisionHistory,
        string? workingContent = null)
    {
        var draft = new DraftDocument(id, department, deliverable, status);
        draft._proposedTopics.AddRange(proposedTopics ?? Enumerable.Empty<string>());
        draft._revisionHistory.AddRange(revisionHistory ?? Enumerable.Empty<RevisionFeedback>());
        draft.WorkingContent = workingContent;
        return draft;
    }

    /// <summary>Nom de fichier canonique <c>DIR.deliverable.DOCX</c> (domain-model.md §BC-03).</summary>
    public string Filename => $"{Department.Code}.{Deliverable}.DOCX";

    /// <summary>Un Draft en retard : encore Pending et échéance dépassée (dérivé, US-036/US-002).</summary>
    public bool IsOverdue(Deadline deadline, DateTimeOffset now) =>
        Status == DraftStatus.Pending && deadline.IsOverdue(now);

    /// <summary>
    /// Remplace la liste des sujets proposés en refusant tout dépassement de la borne (US-032).
    /// </summary>
    public void SetProposedTopics(IEnumerable<string> topics)
    {
        ArgumentNullException.ThrowIfNull(topics);
        var cleaned = topics
            .Select((t, i) => RequestsText.SanitizeRequired(t, $"topic[{i}]", RequestsText.MaxTitleLength))
            .ToList();
        if (cleaned.Count > MaxProposedTopics)
            throw new RequestsValidationException(
                "proposedTopics", $"Le nombre de sujets proposés est limité à {MaxProposedTopics}.");
        _proposedTopics.Clear();
        _proposedTopics.AddRange(cleaned);
    }

    /// <summary>
    /// Sauvegarde un brouillon serveur (US-032, R-AUDIT-05) : mémorise le contenu de travail neutralisé et
    /// les sujets proposés SANS soumettre. Autorisé uniquement depuis <see cref="DraftStatus.Pending"/> (un
    /// Draft soumis/clos n'est plus éditable). Aucune <see cref="Contribution"/> n'est créée, aucun événement
    /// de soumission n'est émis : le Draft reste Pending.
    /// </summary>
    public void SaveWork(string? content, IEnumerable<string> topics)
    {
        if (Status != DraftStatus.Pending)
            throw new RequestsValidationException(
                "DraftStatus", "Le brouillon ne peut être enregistré que sur une demande en attente (Pending).");
        SetProposedTopics(topics);
        WorkingContent = RequestsText.SanitizeOptional(content, "content");
    }

    // --- Machine à états (gardes de transition) — domain-model.md §BC-03. ---

    /// <summary>Pending → Submitted (R-CON-01 : la Contribution est créée par le service appelant).</summary>
    public void Submit()
    {
        if (Status != DraftStatus.Pending)
            throw new RequestsValidationException(
                "DraftStatus", "Seul un Draft en attente (Pending) peut être soumis.");
        Status = DraftStatus.Submitted;
    }

    /// <summary>Pending → NoInputsIntended (R-INP-04) : clôture propre, aucune Contribution créée.</summary>
    public void DeclareNoInputs()
    {
        if (Status != DraftStatus.Pending)
            throw new RequestsValidationException(
                "DraftStatus", "« Aucune contribution prévue » n'est possible que depuis un Draft en attente (Pending).");
        Status = DraftStatus.NoInputsIntended;
    }

    /// <summary>
    /// Submitted → Pending (reset/feedback, R-INP-05). Conserve l'historique (append) ; le service
    /// invalide la sélectabilité de la Contribution associée (R-CON-02).
    /// </summary>
    public void ResetToPending(string byProfileId, string feedback, DateTimeOffset atUtc)
    {
        if (Status != DraftStatus.Submitted)
            throw new RequestsValidationException(
                "DraftStatus", "Seul un Draft soumis (Submitted) peut être renvoyé pour révision.");
        var safeFeedback = RequestsText.SanitizeRequired(feedback, "feedback", RequestsText.MaxLongTextLength);
        _revisionHistory.Add(new RevisionFeedback(atUtc, byProfileId, safeFeedback));
        Status = DraftStatus.Pending;
    }

    /// <summary>Pending|Submitted → CancelledByDataDoc (R-INP-03) : transition d'état, jamais suppression physique.</summary>
    public void Cancel()
    {
        if (Status is not (DraftStatus.Pending or DraftStatus.Submitted))
            throw new RequestsValidationException(
                "DraftStatus", "Seul un Draft en attente (Pending) ou soumis (Submitted) peut être annulé.");
        Status = DraftStatus.CancelledByDataDoc;
    }
}

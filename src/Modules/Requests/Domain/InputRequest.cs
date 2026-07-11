using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Requests.Domain;

/// <summary>
/// Aggregate Root <c>InputRequest</c> (domain-model.md §BC-03). Point d'entrée du Parcours 2
/// (demande d'inputs → contribution → assemblage). Protège ses invariants :
/// R-INP-01 (champs obligatoires + ≥1 Department), R-INP-02 (un <see cref="DraftDocument"/> par
/// Department ciblée), R-INP-03 (annulation = transition, jamais suppression). Les autres BC ne le
/// référencent que par <see cref="Id"/> (jamais par ses entités internes).
///
/// Convention bilingue (DEC-0021) : le domaine conserve les termes canoniques EN ; les libellés FR
/// sont portés par la couche UI.
/// </summary>
public sealed class InputRequest
{
    private readonly List<DraftDocument> _drafts = new();

    public RequestId Id { get; }

    /// <summary>Mission de rattachement (identité seule, BC-02). Optionnelle au MVP (demande hors mission possible).</summary>
    public MissionRef? Mission { get; }

    /// <summary>Réunion liée (identité seule, optionnelle).</summary>
    public string? MeetingRef { get; }

    public string Title { get; }
    public string Deliverables { get; }
    public string Topic { get; }
    public string? Audience { get; }
    public string? TypeOfSpeech { get; }
    public string? Length { get; }
    public string? Comments { get; }

    public Deadline SendBy { get; }

    /// <summary>Niveau de classification porté par la demande (C1 par défaut, élevable — US-030). Hérité par les Drafts et Contributions.</summary>
    public ConfidentialityLevel Classification { get; }

    public IReadOnlyList<DraftDocument> Drafts => _drafts;

    private InputRequest(
        RequestId id, MissionRef? mission, string? meetingRef,
        string title, string deliverables, string topic, string? audience, string? typeOfSpeech,
        string? length, string? comments, Deadline sendBy, ConfidentialityLevel classification)
    {
        Id = id;
        Mission = mission;
        MeetingRef = meetingRef;
        Title = title;
        Deliverables = deliverables;
        Topic = topic;
        Audience = audience;
        TypeOfSpeech = typeOfSpeech;
        Length = length;
        Comments = comments;
        SendBy = sendBy;
        Classification = classification;
    }

    /// <summary>
    /// Crée une demande d'inputs et génère EXACTEMENT un <see cref="DraftDocument"/> Pending par
    /// Department ciblée distincte (R-INP-01 + R-INP-02). Tous les champs texte sont neutralisés
    /// (SEC-REQ-19). <paramref name="targetDepartments"/> est dédupliqué (pas de doublon, pas d'omission).
    /// </summary>
    public static InputRequest Create(
        RequestId id,
        MissionRef? mission,
        string? meetingRef,
        string? title,
        string? deliverables,
        string? topic,
        string? audience,
        string? typeOfSpeech,
        string? length,
        string? comments,
        IReadOnlyCollection<Department> targetDepartments,
        Deadline sendBy,
        ConfidentialityLevel classification,
        Func<string> draftIdFactory)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(sendBy);
        ArgumentNullException.ThrowIfNull(draftIdFactory);

        // R-INP-01 : champs obligatoires (neutralisés) + ≥1 Department.
        var safeTitle = RequestsText.SanitizeRequired(title, "Title");
        var safeDeliverables = RequestsText.SanitizeRequired(deliverables, "Deliverables");
        var safeTopic = RequestsText.SanitizeRequired(topic, "Topic");
        var safeAudience = RequestsText.SanitizeOptional(audience, "Audience");
        var safeTypeOfSpeech = RequestsText.SanitizeOptional(typeOfSpeech, "TypeOfSpeech");
        var safeLength = RequestsText.SanitizeOptional(length, "Length");
        var safeComments = RequestsText.SanitizeOptional(comments, "Comments");
        var safeMeeting = RequestsText.SanitizeOptional(meetingRef, "MeetingRef");

        if (targetDepartments is null || targetDepartments.Count == 0)
            throw new RequestsValidationException(
                "TargetDepartments", "Au moins une Department doit être ciblée (R-INP-01).");

        if (!Enum.IsDefined(classification))
            throw new RequestsValidationException("Classification", "Niveau de classification hors ensemble autorisé.");

        var request = new InputRequest(
            id, mission, safeMeeting, safeTitle, safeDeliverables, safeTopic,
            safeAudience, safeTypeOfSpeech, safeLength, safeComments, sendBy, classification);

        // R-INP-02 : un Draft par Department distincte (dédup ordonnée, pas de doublon ni d'omission).
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var department in targetDepartments)
        {
            if (!seen.Add(department.Code))
                continue;
            request._drafts.Add(DraftDocument.CreatePending(
                DraftId.Of(draftIdFactory()), department, safeDeliverables));
        }

        return request;
    }

    /// <summary>Reconstruit une demande depuis un état persisté déjà validé (clone / rehydratation).</summary>
    public static InputRequest Rehydrate(
        RequestId id, MissionRef? mission, string? meetingRef,
        string title, string deliverables, string topic, string? audience, string? typeOfSpeech,
        string? length, string? comments, Deadline sendBy, ConfidentialityLevel classification,
        IEnumerable<DraftDocument> drafts)
    {
        var request = new InputRequest(
            id, mission, meetingRef, title, deliverables, topic, audience, typeOfSpeech,
            length, comments, sendBy, classification);
        request._drafts.AddRange(drafts ?? Enumerable.Empty<DraftDocument>());
        return request;
    }

    /// <summary>Retrouve le Draft d'une Department donnée (cloisonnement — R-INP-06).</summary>
    public DraftDocument? DraftFor(Department department) =>
        _drafts.FirstOrDefault(d => d.Department == department);

    /// <summary>Retrouve un Draft par identité (accès direct — validé contre le périmètre par la couche application).</summary>
    public DraftDocument? DraftById(DraftId draftId) =>
        _drafts.FirstOrDefault(d => d.Id == draftId);

    /// <summary>
    /// Annule la demande entière : chaque Draft encore actif (Pending/Submitted) passe
    /// CancelledByDataDoc (R-INP-03). Aucune donnée n'est détruite ; les Contributions déjà soumises
    /// sont conservées (rendues non sélectionnables par le service — R-CON-02).
    /// </summary>
    public IReadOnlyList<DraftId> CancelAllActive()
    {
        var cancelled = new List<DraftId>();
        foreach (var draft in _drafts)
        {
            if (draft.Status is DraftStatus.Pending or DraftStatus.Submitted)
            {
                draft.Cancel();
                cancelled.Add(draft.Id);
            }
        }
        return cancelled;
    }
}

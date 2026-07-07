using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Planning.Domain;

/// <summary>
/// Aggregate Root <c>Engagement</c> (Mission/Event, vue planification — domain-model.md §BC-01).
/// Protège ses invariants : R-ENG-01 (DateRange), R-ENG-02 (Meeting ⊂ 1 Engagement),
/// R-ENG-03 (interne/confidentiel = groupe restreint, appliqué à la lecture par la couche application),
/// R-ENG-04 (provisioning workspace ssi Approved). Les autres BC ne le référencent que par
/// <see cref="Id"/> (jamais par ses entités internes).
///
/// Convention UI : un seul mot exposé côté utilisateur = « Mission » ; l'entité canonique EN reste
/// « Engagement » (tooltip/aria-label). Le domaine conserve le terme canonique.
/// </summary>
public sealed class Engagement
{
    private readonly List<EngagementDecision> _decisionHistory = new();
    private readonly List<Meeting> _meetings = new();

    public EngagementId Id { get; }
    public string Title { get; private set; }
    public EngagementType Type { get; }
    public string Country { get; }
    public string Location { get; }
    public DateRange Dates { get; }

    /// <summary>Niveau de confidentialité (réutilise le VO partagé BC-08). C2/C3 = périmètre interne (R-ENG-03).</summary>
    public ConfidentialityLevel Confidentiality { get; }

    /// <summary>Décision d'engagement COURANTE (VO immuable). Initialement Pending (US-011).</summary>
    public EngagementDecision Decision { get; private set; }

    /// <summary>Historique tracé des décisions (aucun écrasement silencieux — US-012).</summary>
    public IReadOnlyList<EngagementDecision> DecisionHistory => _decisionHistory;

    public IReadOnlyList<Meeting> Meetings => _meetings;

    private Engagement(
        EngagementId id, string title, EngagementType type, string country, string location,
        DateRange dates, ConfidentialityLevel confidentiality)
    {
        Id = id;
        Title = title;
        Type = type;
        Country = country;
        Location = location;
        Dates = dates;
        Confidentiality = confidentiality;
        Decision = EngagementDecision.Pending();
    }

    /// <summary>
    /// Enregistre une invitation en un Engagement à l'état Pending (US-011).
    /// Neutralise/borne Title, Country, Location ; DateRange déjà validé (R-ENG-01) ;
    /// EngagementType contraint par le type énuméré (ensemble fermé).
    /// </summary>
    public static Engagement Register(
        EngagementId id,
        string? title,
        EngagementType type,
        string? country,
        string? location,
        DateRange dates,
        ConfidentialityLevel confidentiality)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(dates);
        if (!Enum.IsDefined(type))
            throw new PlanningValidationException("EngagementType", "Type d'engagement hors de l'ensemble autorisé.");

        var safeTitle = PlanningText.Sanitize(title, "Title");
        var safeCountry = PlanningText.Sanitize(country, "Country", maxLength: 100);
        var safeLocation = PlanningText.Sanitize(location, "Location", maxLength: 200);

        return new Engagement(id, safeTitle, type, safeCountry, safeLocation, dates, confidentiality);
    }

    /// <summary>
    /// Reconstruit un engagement depuis un état déjà validé (persistance/clone copy-on-read).
    /// N'applique PAS la neutralisation ni la validation (état persisté déjà conforme). L'ordre de
    /// l'historique de décision est préservé ; la décision courante = dernière entrée (ou Pending).
    /// </summary>
    public static Engagement Rehydrate(
        EngagementId id, string title, EngagementType type, string country, string location,
        DateRange dates, ConfidentialityLevel confidentiality,
        IEnumerable<EngagementDecision> decisionHistory, IEnumerable<Meeting> meetings)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(dates);
        var engagement = new Engagement(id, title, type, country, location, dates, confidentiality);
        foreach (var d in decisionHistory ?? Enumerable.Empty<EngagementDecision>())
        {
            engagement._decisionHistory.Add(d);
            engagement.Decision = d;
        }
        foreach (var m in meetings ?? Enumerable.Empty<Meeting>())
            engagement._meetings.Add(m);
        return engagement;
    }

    /// <summary>Périmètre interne/confidentiel (C2/C3) au sens R-ENG-03 : réservé au groupe restreint.</summary>
    public bool IsInternal => Confidentiality >= ConfidentialityLevel.Confidential;

    /// <summary>
    /// Trace une décision d'engagement (US-012). Transition depuis Pending uniquement :
    /// une décision terminale n'est jamais écrasée (réouverture = post-MVP). L'horodatage et
    /// l'auteur viennent du serveur. Émet conceptuellement <c>EngagementDecisionRecorded</c> (BC-10).
    /// </summary>
    public EngagementDecision RecordDecision(EngagementDecision decision)
    {
        ArgumentNullException.ThrowIfNull(decision);
        if (Decision.IsTerminal)
            throw new PlanningValidationException(
                "action", "La décision d'engagement est déjà prise (réouverture hors périmètre MVP).");

        _decisionHistory.Add(decision);
        Decision = decision;
        return decision;
    }

    /// <summary>R-ENG-04 : le provisioning d'un Mission Workspace (BC-02) n'est autorisé que si Approved.</summary>
    public bool IsWorkspaceProvisioningAllowed => Decision.IsApproved;

    // --- Meetings (US-023) : entités internes, gérées seulement via l'agrégat (R-ENG-02). ---

    public Meeting AddMeeting(Meeting meeting)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        if (_meetings.Any(m => m.Id == meeting.Id))
            throw new PlanningValidationException("meetingId", "Une réunion avec cet identifiant existe déjà.");
        _meetings.Add(meeting);
        return meeting;
    }

    public Meeting UpdateMeeting(MeetingId meetingId, string? title, MeetingSlot slot)
    {
        var meeting = _meetings.FirstOrDefault(m => m.Id == meetingId)
            ?? throw new PlanningValidationException("meetingId", "Réunion introuvable sur cet engagement.");
        meeting.Update(title, slot);
        return meeting;
    }

    /// <summary>Supprime une réunion sans affecter les autres réunions de l'engagement (US-023).</summary>
    public bool RemoveMeeting(MeetingId meetingId)
    {
        var meeting = _meetings.FirstOrDefault(m => m.Id == meetingId);
        if (meeting is null) return false;
        _meetings.Remove(meeting);
        return true;
    }
}

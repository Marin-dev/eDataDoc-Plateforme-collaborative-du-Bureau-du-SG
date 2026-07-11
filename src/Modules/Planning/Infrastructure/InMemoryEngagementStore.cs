using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;

namespace EDataDoc.Modules.Planning.Infrastructure;

/// <summary>Levée quand le référentiel est indisponible (simule l'état Erreur — US-011/012/023).</summary>
public sealed class EngagementStoreUnavailableException : Exception
{
    public EngagementStoreUnavailableException() : base("Référentiel des engagements indisponible.") { }
}

/// <summary>
/// Adaptateur en mémoire du référentiel BC-01 (MVP / support de test).
///
/// Sémantique COPY-ON-READ : <see cref="TryGet"/> renvoie un CLONE de l'état committé, et
/// <see cref="Save"/> remplace le snapshot committé. Conséquence : si <see cref="Save"/> échoue
/// (service indisponible), l'état committé reste INCHANGÉ et le clone muté est simplement abandonné
/// — garantit « l'état de l'engagement n'est pas modifié » à l'état Erreur (US-012).
///
/// L'adaptateur EF Core (schéma <c>planning</c>) le remplacera sans toucher au domaine.
/// </summary>
public sealed class InMemoryEngagementStore : IEngagementStore
{
    private readonly Dictionary<string, Engagement> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE (état Erreur — US-011/012/023).</summary>
    public bool SimulateUnavailable { get; set; }

    /// <summary>Interrupteur de test : force l'indisponibilité à la LECTURE (état Erreur — US-010/013).</summary>
    public bool SimulateReadUnavailable { get; set; }

    public void Save(Engagement engagement)
    {
        ArgumentNullException.ThrowIfNull(engagement);
        if (SimulateUnavailable)
            throw new EngagementStoreUnavailableException();
        _committed[engagement.Id.Value] = Clone(engagement);
    }

    public bool TryGet(EngagementId id, out Engagement engagement)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new EngagementStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            engagement = Clone(committed);
            return true;
        }
        engagement = null!;
        return false;
    }

    public IReadOnlyList<Engagement> All()
    {
        if (SimulateReadUnavailable)
            throw new EngagementStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    /// <summary>Clone profond du sous-ensemble muable (décisions VO immuables ; réunions recréées).</summary>
    private static Engagement Clone(Engagement source) =>
        Engagement.Rehydrate(
            source.Id, source.Title, source.Type, source.Country, source.Location,
            source.Dates, source.Confidentiality,
            source.DecisionHistory,
            source.Meetings.Select(m => Meeting.Rehydrate(m.Id, m.EngagementId, m.MissionId, m.Title, m.Slot)));
}

/// <summary>
/// Fournisseur d'identité en mémoire (préfixe + compteur) — déterministe pour les tests. Réutilisé pour
/// les demandes de participation (préfixe "PRQ", ADR-036 §3) : implémente donc aussi
/// <see cref="IParticipationRequestIdFactory"/> (même contrat <c>NewId()</c>).
/// </summary>
public sealed class SequentialEngagementIdFactory : IEngagementIdFactory, IParticipationRequestIdFactory
{
    private readonly string _prefix;
    private int _counter;

    public SequentialEngagementIdFactory(string prefix = "ENG") => _prefix = prefix;

    public string NewId() => $"{_prefix}-{++_counter:D4}";
}

/// <summary>Levée quand le référentiel des réunions mission-only est indisponible (état Erreur — ADR-037).</summary>
public sealed class MeetingStoreUnavailableException : Exception
{
    public MeetingStoreUnavailableException() : base("Référentiel des réunions indisponible.") { }
}

/// <summary>
/// Adaptateur en mémoire des réunions MISSION-ONLY (ADR-037, R-MTG-04). Sémantique COPY-ON-READ (même patron
/// que <see cref="InMemoryEngagementStore"/>) : <see cref="TryGet"/>/<see cref="ByMission"/> renvoient des
/// CLONES ; <see cref="Save"/> remplace le snapshot committé. L'adaptateur EF Core (schéma <c>planning</c>)
/// le remplacera sans toucher au domaine.
/// </summary>
public sealed class InMemoryMeetingStore : IMeetingStore
{
    private readonly Dictionary<string, Meeting> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE.</summary>
    public bool SimulateUnavailable { get; set; }

    /// <summary>Interrupteur de test : force l'indisponibilité à la LECTURE.</summary>
    public bool SimulateReadUnavailable { get; set; }

    public void Save(Meeting meeting)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        if (SimulateUnavailable)
            throw new MeetingStoreUnavailableException();
        _committed[meeting.Id.Value] = Clone(meeting);
    }

    public bool TryGet(MeetingId id, out Meeting meeting)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new MeetingStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            meeting = Clone(committed);
            return true;
        }
        meeting = null!;
        return false;
    }

    public bool Remove(MeetingId id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateUnavailable)
            throw new MeetingStoreUnavailableException();
        return _committed.Remove(id.Value);
    }

    public IReadOnlyList<Meeting> ByMission(MeetingMissionId missionId)
    {
        ArgumentNullException.ThrowIfNull(missionId);
        if (SimulateReadUnavailable)
            throw new MeetingStoreUnavailableException();
        return _committed.Values
            .Where(m => m.MissionId is not null && m.MissionId == missionId)
            .Select(Clone)
            .ToList();
    }

    private static Meeting Clone(Meeting m) => Meeting.Rehydrate(m.Id, m.EngagementId, m.MissionId, m.Title, m.Slot);
}

/// <summary>
/// Adaptateur NO-OP par défaut du port <see cref="IMissionMeetingRefSink"/> : n'enregistre rien. Utilisé quand
/// aucune prise BC-01 → BC-02 n'est composée (tests BC-01 isolés). En host, l'adaptateur réel met à jour
/// l'espace mission pour garder le <c>meetingCount</c> cohérent (R-MTG-03/04).
/// </summary>
public sealed class NoOpMissionMeetingRefSink : IMissionMeetingRefSink
{
    public static readonly NoOpMissionMeetingRefSink Instance = new();
    public void Register(string missionId, string meetingId) { }
    public void Unregister(string missionId, string meetingId) { }
}

/// <summary>Levée quand le référentiel des demandes de participation est indisponible (état Erreur — US-095).</summary>
public sealed class ParticipationRequestStoreUnavailableException : Exception
{
    public ParticipationRequestStoreUnavailableException() : base("Référentiel des demandes de participation indisponible.") { }
}

/// <summary>
/// Adaptateur en mémoire du référentiel des demandes de participation (MVP / support de test — US-095).
/// Même sémantique COPY-ON-READ que <see cref="InMemoryEngagementStore"/> : <see cref="TryGet"/> renvoie un
/// CLONE de l'état committé ; si <see cref="Save"/> échoue (indisponible), l'état committé reste INCHANGÉ.
/// </summary>
public sealed class InMemoryParticipationRequestStore : IParticipationRequestStore
{
    private readonly Dictionary<string, ParticipationRequest> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE (état Erreur — US-095).</summary>
    public bool SimulateUnavailable { get; set; }

    /// <summary>Interrupteur de test : force l'indisponibilité à la LECTURE (état Erreur — US-095).</summary>
    public bool SimulateReadUnavailable { get; set; }

    public void Save(ParticipationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (SimulateUnavailable)
            throw new ParticipationRequestStoreUnavailableException();
        _committed[request.Id.Value] = Clone(request);
    }

    public bool TryGet(ParticipationRequestId id, out ParticipationRequest request)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new ParticipationRequestStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            request = Clone(committed);
            return true;
        }
        request = null!;
        return false;
    }

    public IReadOnlyList<ParticipationRequest> All()
    {
        if (SimulateReadUnavailable)
            throw new ParticipationRequestStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    /// <summary>Clone profond (décisions VO immuables ; historique recopié dans l'ordre).</summary>
    private static ParticipationRequest Clone(ParticipationRequest source) =>
        ParticipationRequest.Rehydrate(
            source.Id, source.RequestingDepartment, source.SubmittedByProfileId, source.Subject,
            source.Justification, source.TargetReference, source.RelatedEngagement, source.SubmittedAtUtc,
            source.DecisionHistory);
}

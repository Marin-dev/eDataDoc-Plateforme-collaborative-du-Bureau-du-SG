using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Planning.Domain;

/// <summary>
/// Objet <c>Meeting</c> (Réunion — domain-model.md §BC-01/BC-02, ADR-037). Porte DEUX liens optionnels —
/// <see cref="EngagementId"/> et <see cref="MissionId"/> — avec l'invariant R-MTG-01 « au moins un des
/// deux présent ». Trois cas de vie légitimes : engagement-only (R-MTG-02, pré-mission), deux-liens
/// (R-MTG-03, héritage au provisioning), mission-only (R-MTG-04). L'intitulé est neutralisé (anti-XSS) et
/// le créneau validé (R-MTG-06). La classification est HÉRITÉE de l'engagement ET/OU de la mission liée
/// (R-MTG-05), pas stockée ici : évite toute désynchronisation.
///
/// Remplace R-ENG-02 (« un Meeting appartient à exactement un Engagement ») — superséded par R-MTG-01.
/// </summary>
public sealed class Meeting
{
    public MeetingId Id { get; }

    /// <summary>Lien vers l'Engagement (optionnel, R-MTG-02). Renseigné pour une réunion créée côté engagement.</summary>
    public EngagementId? EngagementId { get; private set; }

    /// <summary>Lien vers la Mission (optionnel, R-MTG-03/04). Renseigné à la propagation ou à la création mission-only.</summary>
    public MeetingMissionId? MissionId { get; private set; }

    /// <summary>Intitulé neutralisé et borné (SEC-REQ-19).</summary>
    public string Title { get; private set; }

    public MeetingSlot Slot { get; private set; }

    private Meeting(MeetingId id, EngagementId? engagementId, MeetingMissionId? missionId, string title, MeetingSlot slot)
    {
        Id = id;
        EngagementId = engagementId;
        MissionId = missionId;
        Title = title;
        Slot = slot;
    }

    /// <summary>
    /// Reconstruit une réunion depuis un état déjà validé (persistance/clone). N'applique PAS la
    /// neutralisation (la valeur stockée est déjà inerte) : utilisé par l'adaptateur de persistance.
    /// </summary>
    public static Meeting Rehydrate(MeetingId id, EngagementId? engagementId, MeetingMissionId? missionId, string title, MeetingSlot slot)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(slot);
        return new Meeting(id, engagementId, missionId, title, slot);
    }

    /// <summary>
    /// Crée une réunion valide (intitulé neutralisé, créneau cohérent, R-MTG-06). Invariant R-MTG-01 :
    /// au moins un des deux liens (engagement OU mission) doit être présent, sinon rejet.
    /// </summary>
    public static Meeting Create(MeetingId id, EngagementId? engagementId, MeetingMissionId? missionId, string? title, MeetingSlot slot)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(slot);
        if (engagementId is null && missionId is null)
            throw new PlanningValidationException("link", "Une réunion doit être liée à un engagement et/ou à une mission (R-MTG-01).");
        var safeTitle = PlanningText.Sanitize(title, "meetingTitle");
        return new Meeting(id, engagementId, missionId, safeTitle, slot);
    }

    /// <summary>Met à jour l'intitulé et/ou le créneau (mêmes invariants qu'à la création). Les liens sont inchangés.</summary>
    public void Update(string? title, MeetingSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        Title = PlanningText.Sanitize(title, "meetingTitle");
        Slot = slot;
    }

    /// <summary>
    /// R-MTG-03 : rattache la réunion à une mission (héritage au provisioning). Ajout de lien, pas de
    /// déplacement : l'<see cref="EngagementId"/> éventuel est conservé. Idempotent : re-lier la MÊME
    /// mission ne change rien ; re-lier une autre mission est refusé (une réunion n'appartient qu'à une mission).
    /// </summary>
    /// <returns><c>true</c> si le lien a été ajouté, <c>false</c> s'il était déjà présent (idempotence).</returns>
    public bool LinkToMission(MeetingMissionId missionId)
    {
        ArgumentNullException.ThrowIfNull(missionId);
        if (MissionId is not null)
        {
            if (MissionId != missionId)
                throw new PlanningValidationException("missionId", "La réunion est déjà rattachée à une autre mission.");
            return false; // déjà lié à cette mission — idempotent.
        }
        MissionId = missionId;
        return true;
    }
}

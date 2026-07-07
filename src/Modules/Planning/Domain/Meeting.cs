using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Planning.Domain;

/// <summary>
/// Entity <c>Meeting</c> (domain-model.md §BC-01, US-023). Appartient à exactement UN
/// <see cref="Engagement"/> (R-ENG-02) : l'entité n'est jamais référencée hors de son agrégat.
/// L'intitulé est neutralisé (anti-XSS) et le créneau validé. La classification est HÉRITÉE
/// de l'engagement (portée par l'agrégat), pas stockée ici : évite toute désynchronisation.
/// </summary>
public sealed class Meeting
{
    public MeetingId Id { get; }

    /// <summary>Intitulé neutralisé et borné (SEC-REQ-19).</summary>
    public string Title { get; private set; }

    public MeetingSlot Slot { get; private set; }

    private Meeting(MeetingId id, string title, MeetingSlot slot)
    {
        Id = id;
        Title = title;
        Slot = slot;
    }

    /// <summary>
    /// Reconstruit une réunion depuis un état déjà validé (persistance/clone). N'applique PAS la
    /// neutralisation (la valeur stockée est déjà inerte) : utilisé par l'adaptateur de persistance.
    /// </summary>
    public static Meeting Rehydrate(MeetingId id, string title, MeetingSlot slot)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(slot);
        return new Meeting(id, title, slot);
    }

    /// <summary>Crée une réunion valide (intitulé neutralisé, créneau cohérent — US-023).</summary>
    public static Meeting Create(MeetingId id, string? title, MeetingSlot slot)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(slot);
        var safeTitle = PlanningText.Sanitize(title, "meetingTitle");
        return new Meeting(id, safeTitle, slot);
    }

    /// <summary>Met à jour l'intitulé et/ou le créneau (mêmes invariants qu'à la création).</summary>
    public void Update(string? title, MeetingSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        Title = PlanningText.Sanitize(title, "meetingTitle");
        Slot = slot;
    }
}

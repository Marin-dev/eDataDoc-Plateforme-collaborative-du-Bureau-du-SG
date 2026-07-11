namespace EDataDoc.Modules.Planning.Domain;

/// <summary>
/// Value Object <c>DateRange</c> (domain-model.md §BC-01). Invariant R-ENG-01 : End &gt;= Start.
/// Immuable : toute plage invalide est rejetée à la construction (validation des entrées, US-011).
/// </summary>
public sealed record DateRange
{
    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    private DateRange(DateTimeOffset start, DateTimeOffset end)
    {
        Start = start;
        End = end;
    }

    /// <summary>Construit une plage valide ou lève <see cref="PlanningValidationException"/> (R-ENG-01).</summary>
    public static DateRange Create(DateTimeOffset start, DateTimeOffset end)
    {
        if (end < start)
            throw new PlanningValidationException(
                "DateRange", "La date de fin doit être postérieure ou égale à la date de début (R-ENG-01).");
        return new DateRange(start, end);
    }

    /// <summary>Vrai si la plage chevauche la fenêtre [from, to] (inclusive) — filtrage calendrier (US-010).</summary>
    public bool OverlapsWindow(DateTimeOffset from, DateTimeOffset to) => Start <= to && End >= from;
}

/// <summary>
/// Créneau d'une <see cref="Meeting"/> (US-023) : date/heure de début et de fin cohérentes.
/// Distinct de <see cref="DateRange"/> (portée engagement) : granularité rendez-vous.
/// </summary>
public sealed record MeetingSlot
{
    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    private MeetingSlot(DateTimeOffset start, DateTimeOffset end)
    {
        Start = start;
        End = end;
    }

    /// <summary>Construit un créneau valide ou lève <see cref="PlanningValidationException"/> (heure de fin &gt;= début).</summary>
    public static MeetingSlot Create(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start)
            throw new PlanningValidationException(
                "slot", "L'heure de fin de la réunion doit être postérieure à l'heure de début.");
        return new MeetingSlot(start, end);
    }
}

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
            source.Meetings.Select(m => Meeting.Rehydrate(m.Id, m.Title, m.Slot)));
}

/// <summary>Fournisseur d'identité en mémoire (préfixe + compteur) — déterministe pour les tests.</summary>
public sealed class SequentialEngagementIdFactory : IEngagementIdFactory
{
    private readonly string _prefix;
    private int _counter;

    public SequentialEngagementIdFactory(string prefix = "ENG") => _prefix = prefix;

    public string NewId() => $"{_prefix}-{++_counter:D4}";
}

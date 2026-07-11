using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Infrastructure;

/// <summary>Levée quand le référentiel est indisponible (simule l'état Erreur — US-020/021/022).</summary>
public sealed class MissionStoreUnavailableException : Exception
{
    public MissionStoreUnavailableException() : base("Référentiel des missions indisponible.") { }
}

/// <summary>
/// Adaptateur en mémoire du référentiel BC-02 (MVP / support de test).
///
/// Sémantique COPY-ON-READ : <see cref="TryGet"/> renvoie un CLONE de l'état committé, et <see cref="Save"/>
/// remplace le snapshot committé. Conséquence : si <see cref="Save"/> échoue (service indisponible), l'état
/// committé reste INCHANGÉ et le clone muté est abandonné — garantit l'ATOMICITÉ du provisioning
/// (US-020 : aucun workspace orphelin) et « aucune donnée perdue » à l'état Erreur.
///
/// L'adaptateur EF Core (schéma <c>mission</c>) le remplacera sans toucher au domaine.
/// </summary>
public sealed class InMemoryMissionWorkspaceStore : IMissionWorkspaceStore
{
    private readonly Dictionary<string, MissionWorkspace> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE (état Erreur — US-020/021/022).</summary>
    public bool SimulateUnavailable { get; set; }

    /// <summary>Interrupteur de test : force l'indisponibilité à la LECTURE (état Erreur — US-021/060).</summary>
    public bool SimulateReadUnavailable { get; set; }

    public void Save(MissionWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        if (SimulateUnavailable)
            throw new MissionStoreUnavailableException();
        _committed[workspace.Id.Value] = Clone(workspace);
    }

    public bool TryGet(MissionId id, out MissionWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new MissionStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            workspace = Clone(committed);
            return true;
        }
        workspace = null!;
        return false;
    }

    public bool ExistsForEngagement(EngagementRef engagement)
    {
        ArgumentNullException.ThrowIfNull(engagement);
        return _committed.Values.Any(w => w.Engagement == engagement);
    }

    public bool TryGetByEngagement(EngagementRef engagement, out MissionWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(engagement);
        if (SimulateReadUnavailable)
            throw new MissionStoreUnavailableException();
        // Association 1:1 Engagement↔Mission (MissionPrimitives) : au plus un workspace par engagement.
        var committed = _committed.Values.FirstOrDefault(w => w.Engagement == engagement);
        if (committed is not null)
        {
            workspace = Clone(committed); // copy-on-read : isole les mutations non committées.
            return true;
        }
        workspace = null!;
        return false;
    }

    public IReadOnlyList<MissionWorkspace> All()
    {
        if (SimulateReadUnavailable)
            throw new MissionStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    /// <summary>Clone profond du sous-ensemble muable (VO/entités recréés) — isole les mutations non committées.</summary>
    private static MissionWorkspace Clone(MissionWorkspace source) =>
        MissionWorkspace.Rehydrate(
            source.Id, source.Engagement, source.Confidentiality, source.Status,
            source.ReportRef, source.ReportState,
            source.Package is null
                ? null
                : MissionPackage.Rehydrate(source.Package.Id, source.Package.FinalDocuments, source.Package.IsCurrentSourceOfTruth),
            source.Logistics.Select(l => LogisticsItem.Rehydrate(l.Id, l.Type, l.Domain, l.Label, l.Classification, l.AttachedFileName)),
            source.MeetingRefs,
            source.InputRequestRefs);
}

/// <summary>Fournisseur d'identités en mémoire (préfixe + compteur) — déterministe pour les tests.</summary>
public sealed class SequentialMissionIdFactory : IMissionIdFactory
{
    private int _mission;
    private int _package;
    private int _report;
    private int _logistics;

    public string NewMissionId() => $"MIS-{++_mission:D4}";
    public string NewPackageId() => $"PKG-{++_package:D4}";
    public string NewReportId() => $"REP-{++_report:D4}";
    public string NewLogisticsId() => $"LOG-{++_logistics:D4}";
}

/// <summary>
/// Limiteur de débit en mémoire à fenêtre glissante (SEC-REQ-27). Compte les provisionings par profil sur
/// une fenêtre ; au-delà du seuil, refuse. Horodatage serveur via <see cref="IClock"/> (jamais client).
/// </summary>
public sealed class SlidingWindowProvisioningThrottle : IProvisioningThrottle
{
    private readonly Edatadoc.Access.Application.IClock _clock;
    private readonly int _maxPerWindow;
    private readonly TimeSpan _window;
    private readonly Dictionary<string, List<DateTimeOffset>> _hits = new(StringComparer.Ordinal);

    public SlidingWindowProvisioningThrottle(Edatadoc.Access.Application.IClock clock, int maxPerWindow = 5, TimeSpan? window = null)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _maxPerWindow = maxPerWindow;
        _window = window ?? TimeSpan.FromMinutes(1);
    }

    public bool TryConsume(string profileId)
    {
        var now = _clock.UtcNow;
        if (!_hits.TryGetValue(profileId, out var list))
        {
            list = new List<DateTimeOffset>();
            _hits[profileId] = list;
        }
        list.RemoveAll(t => now - t > _window);
        if (list.Count >= _maxPerWindow)
            return false;
        list.Add(now);
        return true;
    }
}

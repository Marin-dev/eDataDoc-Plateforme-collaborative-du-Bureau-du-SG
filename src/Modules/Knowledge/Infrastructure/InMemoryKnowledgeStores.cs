using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Infrastructure;

/// <summary>Levée quand un référentiel BC-06 est indisponible (simule l'état Erreur — US-070/071/072/073/081/082).</summary>
public sealed class KnowledgeStoreUnavailableException : Exception
{
    public KnowledgeStoreUnavailableException() : base("Référentiel Knowledge & Archive indisponible.") { }
}

/// <summary>
/// Adaptateur en mémoire du référentiel des <see cref="DecisionRecord"/> (MVP / support de test).
/// Copy-on-read : renvoie des clones, isole les mutations non committées. L'adaptateur EF Core (schéma
/// <c>knowledge</c>) le remplacera sans toucher au domaine.
/// </summary>
public sealed class InMemoryDecisionRecordStore : IDecisionRecordStore
{
    private readonly Dictionary<string, DecisionRecord> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE (état Erreur — US-070).</summary>
    public bool SimulateUnavailable { get; set; }
    /// <summary>Interrupteur de test : force l'indisponibilité à la LECTURE (état Erreur — US-070).</summary>
    public bool SimulateReadUnavailable { get; set; }

    public void Save(DecisionRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (SimulateUnavailable)
            throw new KnowledgeStoreUnavailableException();
        _committed[record.Id.Value] = Clone(record);
    }

    public IReadOnlyList<DecisionRecord> ForMission(MissionRef mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        return _committed.Values.Where(r => r.Mission == mission).Select(Clone).ToList();
    }

    private static DecisionRecord Clone(DecisionRecord r) =>
        DecisionRecord.Rehydrate(r.Id, r.Mission, r.Type, r.Description, r.Owner, r.DueDate, r.CapturedBy, r.CapturedAt);
}

/// <summary>Adaptateur en mémoire du référentiel des <see cref="MissionReport"/> (US-071/072). Copy-on-read.</summary>
public sealed class InMemoryMissionReportStore : IMissionReportStore
{
    private readonly Dictionary<string, MissionReport> _committed = new(StringComparer.Ordinal);

    public bool SimulateUnavailable { get; set; }
    public bool SimulateReadUnavailable { get; set; }

    public void Save(MissionReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (SimulateUnavailable)
            throw new KnowledgeStoreUnavailableException();
        _committed[report.Id.Value] = Clone(report);
    }

    public bool TryGet(ReportId id, out MissionReport report)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            report = Clone(committed);
            return true;
        }
        report = null!;
        return false;
    }

    public bool TryGetByMission(MissionRef mission, out MissionReport report)
    {
        ArgumentNullException.ThrowIfNull(mission);
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        var committed = _committed.Values.FirstOrDefault(r => r.Mission == mission);
        if (committed is not null)
        {
            report = Clone(committed);
            return true;
        }
        report = null!;
        return false;
    }

    private static MissionReport Clone(MissionReport r) =>
        MissionReport.Rehydrate(r.Id, r.Mission, r.Confidentiality, r.Lifecycle, r.PublicationStatus, r.Metadata, r.PublishedBy, r.PublishedAt);
}

/// <summary>
/// Adaptateur en mémoire du référentiel des <see cref="ArchivedMission"/> (US-073). Copy-on-read.
/// L'archive est IMMUABLE (R-ARC-02) : l'écrasement d'une archive existante est refusé.
/// </summary>
public sealed class InMemoryArchivedMissionStore : IArchivedMissionStore
{
    private readonly Dictionary<string, ArchivedMission> _committed = new(StringComparer.Ordinal);

    public bool SimulateUnavailable { get; set; }

    public void Save(ArchivedMission archive)
    {
        ArgumentNullException.ThrowIfNull(archive);
        if (SimulateUnavailable)
            throw new KnowledgeStoreUnavailableException();
        if (_committed.ContainsKey(archive.Id.Value))
            throw new KnowledgeValidationException("archive", "Une archive préservante ne peut être écrasée (R-ARC-02).");
        _committed[archive.Id.Value] = Clone(archive);
    }

    public bool TryGet(ArchiveId id, out ArchivedMission archive)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            archive = Clone(committed);
            return true;
        }
        archive = null!;
        return false;
    }

    public bool ExistsForMission(MissionRef mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        return _committed.Values.Any(a => a.Mission == mission);
    }

    private static ArchivedMission Clone(ArchivedMission a) =>
        ArchivedMission.Rehydrate(a.Id, a.Mission, a.Confidentiality, a.FinalDocuments, a.ArchivedBy, a.ArchivedAt, a.CalendarLinkRedirected);
}

/// <summary>Adaptateur en mémoire du catalogue <see cref="KnowledgeCentreEntry"/> (US-081/082). Copy-on-read.</summary>
public sealed class InMemoryKnowledgeCentreCatalog : IKnowledgeCentreCatalog
{
    private readonly Dictionary<string, KnowledgeCentreEntry> _committed = new(StringComparer.Ordinal);

    public bool SimulateReadUnavailable { get; set; }
    public bool SimulateUnavailable { get; set; }

    public void Save(KnowledgeCentreEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (SimulateUnavailable)
            throw new KnowledgeStoreUnavailableException();
        _committed[entry.Id.Value] = Clone(entry);
    }

    public bool TryGet(EntryId id, out KnowledgeCentreEntry entry)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            entry = Clone(committed);
            return true;
        }
        entry = null!;
        return false;
    }

    public IReadOnlyList<KnowledgeCentreEntry> All()
    {
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    private static KnowledgeCentreEntry Clone(KnowledgeCentreEntry e) =>
        KnowledgeCentreEntry.Rehydrate(e.Id, e.Category, e.Title, e.Department, e.Confidentiality, e.SourceReport, e.SourceMission, e.ReuseCount, e.Body);
}

/// <summary>Adaptateur en mémoire du catalogue des annonces <see cref="DataDocWallPost"/> (O4). Copy-on-read.</summary>
public sealed class InMemoryDataDocWallStore : IDataDocWallStore
{
    private readonly Dictionary<string, DataDocWallPost> _committed = new(StringComparer.Ordinal);

    public bool SimulateReadUnavailable { get; set; }
    public bool SimulateUnavailable { get; set; }

    public void Save(DataDocWallPost post)
    {
        ArgumentNullException.ThrowIfNull(post);
        if (SimulateUnavailable)
            throw new KnowledgeStoreUnavailableException();
        _committed[post.Id.Value] = Clone(post);
    }

    public IReadOnlyList<DataDocWallPost> All()
    {
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    private static DataDocWallPost Clone(DataDocWallPost p) =>
        DataDocWallPost.Rehydrate(p.Id, p.Title, p.Body, p.Category, p.PublishedBy, p.PublishedAt,
            p.Confidentiality, p.Department, p.RelatedMissionId);
}

/// <summary>Adaptateur en mémoire du catalogue des entrées d'annuaire <see cref="DirectoryEntry"/> (O4). Copy-on-read.</summary>
public sealed class InMemoryDirectoryStore : IDirectoryStore
{
    private readonly Dictionary<string, DirectoryEntry> _committed = new(StringComparer.Ordinal);

    public bool SimulateReadUnavailable { get; set; }
    public bool SimulateUnavailable { get; set; }

    public void Save(DirectoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (SimulateUnavailable)
            throw new KnowledgeStoreUnavailableException();
        _committed[entry.Id.Value] = Clone(entry);
    }

    public bool TryGet(DirectoryEntryId id, out DirectoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            entry = Clone(committed);
            return true;
        }
        entry = null!;
        return false;
    }

    public IReadOnlyList<DirectoryEntry> All()
    {
        if (SimulateReadUnavailable)
            throw new KnowledgeStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    private static DirectoryEntry Clone(DirectoryEntry e) =>
        DirectoryEntry.Rehydrate(e.Id, e.Kind, e.Name, e.Role, e.Organization, e.Email, e.Phone, e.City,
            e.ContactPhone, e.Notes, e.Country, e.Confidentiality, e.Department, e.Tags.ToList());
}

/// <summary>Fournisseur d'identités en mémoire (préfixe + compteur) — déterministe pour les tests.</summary>
public sealed class SequentialKnowledgeIdFactory : IKnowledgeIdFactory
{
    private int _report;
    private int _decision;
    private int _archive;
    private int _entry;
    private int _wall;
    private int _directory;

    public string NewReportId() => $"REP-{++_report:D4}";
    public string NewDecisionId() => $"DEC-{++_decision:D4}";
    public string NewArchiveId() => $"ARC-{++_archive:D4}";
    public string NewEntryId() => $"KCE-{++_entry:D4}";
    public string NewWallPostId() => $"WPO-{++_wall:D4}";
    public string NewDirectoryEntryId() => $"DIR-{++_directory:D4}";
}

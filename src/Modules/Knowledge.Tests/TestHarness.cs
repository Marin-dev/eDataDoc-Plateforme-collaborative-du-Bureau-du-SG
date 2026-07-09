using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Tests;

/// <summary>Double de test enregistrant les entrées d'audit BC-06 (adaptateur du port BC-10).</summary>
public sealed class RecordingKnowledgeAuditSink : IKnowledgeAuditSink
{
    public List<KnowledgeAuditEntry> Entries { get; } = new();

    public void Record(KnowledgeAuditEntry entry) => Entries.Add(entry);

    public bool Has(string evt, string outcome) => Entries.Any(e => e.Event == evt && e.Outcome == outcome);

    public bool HasSecurityEvent(string detailContains) =>
        Entries.Any(e => e.Outcome == "Denied" && (e.Detail?.Contains(detailContains) ?? false));

    public bool HasDetail(string detailContains) => Entries.Any(e => e.Detail?.Contains(detailContains) ?? false);
}

/// <summary>Horloge déterministe (horodatage serveur figé) — SEC-REQ-17.</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Double du port BC-08 : autorisation d'un profil sur une mission (US-070/071/073).</summary>
public sealed class FakeMissionAccessPolicy : IMissionAccessPolicy
{
    private readonly HashSet<(string, string)> _authorized = new();

    /// <summary>Autorise un profil (par ProfileId) sur une mission (par MissionId).</summary>
    public void Authorize(string profileId, string missionId) => _authorized.Add((profileId, missionId));

    public bool IsAuthorizedOnMission(AccessProfile profile, MissionRef mission) =>
        _authorized.Contains((profile.ProfileId, mission.Value));
}

/// <summary>
/// Double du port BC-08 : cloisonnement du Knowledge Centre (R-SRC-02). Par défaut, autorise le contenu
/// Public/Internal ; le contenu Confidentiel/Fortement confidentiel n'est accessible qu'aux profils
/// explicitement habilités, et le cloisonnement Department est respecté.
/// </summary>
public sealed class FakeKnowledgeAccessPolicy : IKnowledgeAccessPolicy
{
    private readonly HashSet<string> _confidentialClearance = new();
    private readonly HashSet<(string, string)> _departmentClearance = new();

    /// <summary>Habilite un profil au contenu Confidentiel/Fortement confidentiel (au-delà de Public/Internal).</summary>
    public void ClearConfidential(string profileId) => _confidentialClearance.Add(profileId);

    /// <summary>Habilite un profil à une Department cloisonnée.</summary>
    public void ClearDepartment(string profileId, string department) => _departmentClearance.Add((profileId, department));

    public bool CanAccess(AccessProfile profile, Department? department, ConfidentialityLevel level)
    {
        if (level >= ConfidentialityLevel.Confidential && !_confidentialClearance.Contains(profile.ProfileId))
            return false;
        if (department is not null && !_departmentClearance.Contains((profile.ProfileId, department.Code)))
            return false;
        return true;
    }
}

/// <summary>Double du port BC-02 : contexte d'archivabilité d'une mission (R-MIS-03).</summary>
public sealed class FakeMissionArchivalContextProvider : IMissionArchivalContextProvider
{
    private readonly Dictionary<string, MissionArchivalContext> _ctx = new(StringComparer.Ordinal);
    public bool SimulateUnavailable { get; set; }

    /// <summary>Déclare une mission Executed, archivable (classification + docs finaux hérités).</summary>
    public void Executed(string missionId, ConfidentialityLevel confidentiality = ConfidentialityLevel.PublicInternal, params string[] finalDocs) =>
        _ctx[missionId] = new MissionArchivalContext(true, confidentiality, finalDocs.ToList());

    /// <summary>Déclare une mission connue mais NON Executed (archivage interdit).</summary>
    public void NotExecuted(string missionId, ConfidentialityLevel confidentiality = ConfidentialityLevel.PublicInternal) =>
        _ctx[missionId] = new MissionArchivalContext(false, confidentiality, new List<string>());

    public MissionArchivalContext? GetArchivalContext(MissionRef mission)
    {
        if (SimulateUnavailable)
            throw new KnowledgeStoreUnavailableException();
        return _ctx.TryGetValue(mission.Value, out var c) ? c : null;
    }
}

/// <summary>Double du port BC-01/BC-02 : redirection du lien calendaire vers l'archive (US-073).</summary>
public sealed class FakeCalendarLinkRedirector : ICalendarLinkRedirector
{
    public bool SimulateFailure { get; set; }
    public List<(string Mission, string Archive)> Redirected { get; } = new();

    public bool RedirectToArchive(MissionRef mission, ArchiveId archive)
    {
        if (SimulateFailure)
            return false;
        Redirected.Add((mission.Value, archive.Value));
        return true;
    }
}

/// <summary>Double du port BC-02 : mission cible du réemploi (US-082). Éditabilité + rattachement de contenu.</summary>
public sealed class FakeReuseTargetGateway : IReuseTargetGateway
{
    private readonly HashSet<(string, string)> _editable = new();
    public List<(string Target, string Entry)> Attached { get; } = new();
    public bool SimulateAttachFailure { get; set; }

    /// <summary>Déclare une mission cible éditable par un profil.</summary>
    public void MakeEditable(string profileId, string targetMissionId) => _editable.Add((profileId, targetMissionId));

    public bool IsEditableTarget(AccessProfile profile, MissionRef targetMission) =>
        _editable.Contains((profile.ProfileId, targetMission.Value));

    public IReadOnlyList<EditableMissionTarget> ListEditableTargets(AccessProfile profile) =>
        _editable
            .Where(e => e.Item1 == profile.ProfileId)
            .Select(e => new EditableMissionTarget(e.Item2, e.Item2))
            .ToList();

    public bool AttachReusedContent(MissionRef targetMission, EntryId source)
    {
        if (SimulateAttachFailure)
            return false;
        Attached.Add((targetMission.Value, source.Value));
        return true;
    }
}

/// <summary>Runner minimal : agrège les résultats, imprime un rapport, expose un code de sortie.</summary>
public sealed class TestRunner
{
    private int _passed;
    private int _failed;
    /// <summary>Nombre de scénarios en échec — consommé par le pont xUnit (dotnet test / CI TRX).</summary>
    public int FailedCount => _failed;
    /// <summary>Nombre de scénarios réussis — utile pour tracer la couverture sous xUnit.</summary>
    public int PassedCount => _passed;
    private string _section = "(global)";

    public void Section(string name)
    {
        _section = name;
        Console.WriteLine();
        Console.WriteLine($"== {name} ==");
    }

    public void Check(string scenario, bool condition)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine($"  [PASS] {scenario}");
        }
        else
        {
            _failed++;
            Console.WriteLine($"  [FAIL] {_section} :: {scenario}");
        }
    }

    public int Summary()
    {
        Console.WriteLine();
        Console.WriteLine($"---- Résultat : {_passed} PASS / {_failed} FAIL ----");
        return _failed == 0 ? 0 : 1;
    }
}

/// <summary>Fabrique de contexte de test : un KnowledgeModule frais + doubles de tous les ports transverses.</summary>
public sealed class TestContext
{
    public RecordingKnowledgeAuditSink Audit { get; } = new();
    public FakeClock Clock { get; } = new();
    public FakeMissionAccessPolicy MissionAccess { get; } = new();
    public FakeKnowledgeAccessPolicy KnowledgeAccess { get; } = new();
    public FakeMissionArchivalContextProvider Archival { get; } = new();
    public FakeCalendarLinkRedirector Calendar { get; } = new();
    public FakeReuseTargetGateway ReuseGateway { get; } = new();

    public InMemoryDecisionRecordStore DecisionStore { get; } = new();
    public InMemoryMissionReportStore ReportStore { get; } = new();
    public InMemoryArchivedMissionStore ArchiveStore { get; } = new();
    public InMemoryKnowledgeCentreCatalog Catalog { get; } = new();
    public InMemoryDataDocWallStore WallStore { get; } = new();
    public InMemoryDirectoryStore DirectoryStore { get; } = new();

    public KnowledgeModule Module { get; }

    public TestContext()
    {
        Module = new KnowledgeModule(
            Audit, MissionAccess, KnowledgeAccess, Archival, Calendar, ReuseGateway,
            clock: Clock,
            decisionStore: DecisionStore, reportStore: ReportStore, archiveStore: ArchiveStore, catalog: Catalog,
            idFactory: new SequentialKnowledgeIdFactory(),
            wallStore: WallStore, directoryStore: DirectoryStore);
    }

    /// <summary>Profil simulé (rôle + portée transverse). La portée fine est gérée par les ports d'accès.</summary>
    public static AccessProfile Profile(Role role) =>
        new(role.ToString(), role, PermissionScope.AllDepartmentsScope());

    /// <summary>Amorce un Mission Report auto-créé (Created/Unpublished) directement dans le store (R-REP-01).</summary>
    public MissionReport SeedReport(string reportId, string missionId, ConfidentialityLevel level = ConfidentialityLevel.PublicInternal)
    {
        var report = MissionReport.AutoCreate(ReportId.Of(reportId), MissionRef.Of(missionId), level);
        ReportStore.Save(report);
        return report;
    }

    /// <summary>Amorce un Mission Report enrichi (Enriched/Unpublished) prêt à publier (US-072).</summary>
    public MissionReport SeedEnrichedReport(string reportId, string missionId, ConfidentialityLevel level = ConfidentialityLevel.PublicInternal)
    {
        var report = MissionReport.AutoCreate(ReportId.Of(reportId), MissionRef.Of(missionId), level);
        report.Enrich(ReportMetadata.Of("Sommet bilatéral", Clock.UtcNow, Clock.UtcNow.AddDays(1), "Genève", "Suisse", null));
        ReportStore.Save(report);
        return report;
    }

    /// <summary>Amorce une entrée du Knowledge Centre (référence/template/guideline). Le <paramref name="body"/> (contenu texte E5) est OPTIONNEL.</summary>
    public KnowledgeCentreEntry SeedEntry(
        string entryId, KnowledgeCategory category, string title,
        ConfidentialityLevel level = ConfidentialityLevel.PublicInternal, string? department = null, string? body = null)
    {
        var dept = department is null ? null : Department.Of(department);
        var entry = KnowledgeCentreEntry.Create(EntryId.Of(entryId), category, title, dept, level, body: body);
        Catalog.Save(entry);
        return entry;
    }

    /// <summary>Amorce une annonce du DataDoc Wall directement dans le store (O4).</summary>
    public DataDocWallPost SeedWallPost(
        string id, string title, string body, WallPostCategory category = WallPostCategory.Announcement,
        ConfidentialityLevel level = ConfidentialityLevel.PublicInternal, string author = "P07",
        int daysAgo = 0, string? department = null)
    {
        var dept = department is null ? null : Department.Of(department);
        var post = DataDocWallPost.Publish(WallPostId.Of(id), title, body, category, author,
            Clock.UtcNow.AddDays(-daysAgo), level, dept);
        WallStore.Save(post);
        return post;
    }

    /// <summary>Amorce une entrée d'annuaire Contact directement dans le store (O4).</summary>
    public DirectoryEntry SeedContact(
        string id, string name, ConfidentialityLevel level = ConfidentialityLevel.PublicInternal, string? department = null)
    {
        var dept = department is null ? null : Department.Of(department);
        var entry = DirectoryEntry.CreateContact(DirectoryEntryId.Of(id), name, "Fonction", "Organisation",
            "contact@example.org", "+33 0 00 00 00 00", "France", level, dept);
        DirectoryStore.Save(entry);
        return entry;
    }

    /// <summary>Amorce une entrée d'annuaire Hôtel directement dans le store (O4).</summary>
    public DirectoryEntry SeedHotel(
        string id, string name, ConfidentialityLevel level = ConfidentialityLevel.PublicInternal, string? department = null)
    {
        var dept = department is null ? null : Department.Of(department);
        var entry = DirectoryEntry.CreateHotel(DirectoryEntryId.Of(id), name, "Paris", "France",
            "+33 0 00 00 00 00", "Notes de référence.", level, dept);
        DirectoryStore.Save(entry);
        return entry;
    }

    /// <summary>Amorce une entrée Mission Report adossée à un report (visible seulement si Published).</summary>
    public KnowledgeCentreEntry SeedReportEntry(
        string entryId, string title, string reportId, string missionId,
        ConfidentialityLevel level = ConfidentialityLevel.PublicInternal, string? department = null)
    {
        var dept = department is null ? null : Department.Of(department);
        var entry = KnowledgeCentreEntry.Create(
            EntryId.Of(entryId), KnowledgeCategory.MissionReport, title, dept, level,
            sourceReport: ReportId.Of(reportId), sourceMission: MissionRef.Of(missionId));
        Catalog.Save(entry);
        return entry;
    }
}

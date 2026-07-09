using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Tests;

/// <summary>Double de test enregistrant les entrées d'audit BC-03 (adaptateur du port BC-10).</summary>
public sealed class RecordingRequestsAuditSink : IRequestsAuditSink
{
    public List<RequestsAuditEntry> Entries { get; } = new();

    public void Record(RequestsAuditEntry entry) => Entries.Add(entry);

    public bool Has(string evt, string outcome) =>
        Entries.Any(e => e.Event == evt && e.Outcome == outcome);

    public bool HasDenied(string action) =>
        Entries.Any(e => e.Event == action && e.Outcome == "Denied");

    public bool HasBlocked(string evt) =>
        Entries.Any(e => e.Event == evt && e.Outcome == "Blocked");
}

/// <summary>Horloge déterministe (horodatage serveur figé) — SEC-REQ-17.</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Source de tâches notifications configurable (double du port BC-09 — US-002).</summary>
public sealed class StubNotificationTaskSource : INotificationTaskSource
{
    public List<NotificationTaskItem> Items { get; } = new();

    public IReadOnlyList<NotificationTaskItem> ForProfile(string profileId) => Items;
}

/// <summary>Double enregistrant les émissions BC-03 -> BC-09 (port de notification) — US-036/037.</summary>
public sealed class RecordingRequestsNotificationPort : IRequestsNotificationPort
{
    public List<RequestNotification> Emitted { get; } = new();

    public void Emit(RequestNotification notification) => Emitted.Add(notification);

    public int CountOf(string typeCode) => Emitted.Count(n => n.TypeCode == typeCode);
}

/// <summary>
/// Double enregistrant les rattachements BC-03 → BC-02 (port <see cref="IMissionRequestLinkPort"/>). Prouve
/// que la création d'une demande AVEC MissionId déclenche exactement un rattachement (missionId, requestId),
/// et qu'une demande SANS mission n'en déclenche aucun.
/// </summary>
public sealed class RecordingMissionRequestLinkPort : IMissionRequestLinkPort
{
    public List<(string MissionId, string RequestId)> Links { get; } = new();

    public void LinkInputRequest(string missionId, string requestId) => Links.Add((missionId, requestId));

    public int Count => Links.Count;
}

/// <summary>Scanner configurable : simule un verdict antimalware (fichier propre ou malveillant) — AB-07.</summary>
public sealed class StubAttachmentScanner : IAttachmentScanner
{
    private readonly Func<IncomingAttachment, AttachmentScanResult> _verdict;

    public StubAttachmentScanner(Func<IncomingAttachment, AttachmentScanResult> verdict) => _verdict = verdict;

    public static StubAttachmentScanner AlwaysClean() => new(_ => AttachmentScanResult.Clean());
    public static StubAttachmentScanner AlwaysMalicious() =>
        new(_ => AttachmentScanResult.Rejected("Antimalware:positive"));

    public AttachmentScanResult Scan(IncomingAttachment attachment) => _verdict(attachment);
}

/// <summary>Runner minimal : agrège les résultats, imprime un rapport, expose un code de sortie.</summary>
public sealed class TestRunner
{
    private int _passed;
    private int _failed;
    private string _section = "(global)";

    /// <summary>Nombre de scénarios en échec — consommé par le pont xUnit (dotnet test / CI TRX).</summary>
    public int FailedCount => _failed;
    /// <summary>Nombre de scénarios réussis — utile pour tracer la couverture sous xUnit.</summary>
    public int PassedCount => _passed;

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

/// <summary>Fabrique de contexte de test : un RequestsModule frais + doubles + profils simulés.</summary>
public sealed class TestContext
{
    public RecordingRequestsAuditSink Audit { get; } = new();
    public StubNotificationTaskSource Notifications { get; } = new();
    public FakeClock Clock { get; } = new();
    public InMemoryInputRequestStore RequestStore { get; } = new();
    public InMemoryContributionStore ContributionStore { get; } = new();
    public RequestsModule Module { get; }

    /// <summary>ADR-039 : content store des octets (in-memory NonProduction). Null quand fail-closed (Production).</summary>
    public InMemoryAttachmentContentStore? ContentStore { get; }

    /// <summary>Échéance future par défaut (relative à l'horloge figée).</summary>
    public DateTimeOffset FutureDeadline => Clock.UtcNow.AddDays(14);
    public DateTimeOffset PastInstant => Clock.UtcNow.AddDays(-1);

    /// <summary>Émissions plateforme BC-09 capturées (demande reçue, soumission, relance) — US-036/037.</summary>
    public RecordingRequestsNotificationPort NotificationPort { get; } = new();

    /// <summary>Rattachements BC-03 → BC-02 capturés (compteur « Demandes d'inputs » de l'espace mission US-021).</summary>
    public RecordingMissionRequestLinkPort MissionLink { get; } = new();

    /// <param name="enableContentStore">
    /// ADR-039 : <c>true</c> = content store EN MÉMOIRE branché (NonProduction, octets persistés/relisibles) ;
    /// <c>false</c> = fail-closed (le module utilise le NullAttachmentContentStore — posture Production).
    /// </param>
    public TestContext(IAttachmentScanner? scanner = null, ILinkSchemePolicy? linkPolicy = null, bool enableContentStore = true)
    {
        ContentStore = enableContentStore ? new InMemoryAttachmentContentStore() : null;
        Module = new RequestsModule(
            Audit, Notifications, Clock,
            requestStore: RequestStore,
            contributionStore: ContributionStore,
            scanner: scanner ?? StubAttachmentScanner.AlwaysClean(),
            idFactory: new SequentialRequestIdFactory(),
            notificationEmitter: NotificationPort,
            missionLink: MissionLink,
            // US-046 : par défaut posture Production (https only) ; les tests NonProduction (file:/UNC)
            // passent une politique relâchée.
            linkPolicy: linkPolicy,
            attachmentContentStore: ContentStore);
    }

    // --- Profils simulés (rôle + portée transverse BC-08). ---

    /// <summary>DataDoc/Advisor (P03) — portée transverse (pilote les demandes).</summary>
    public static AccessProfile DataDoc(string id = "P03-DSG") =>
        new(id, Role.P03_DSG, PermissionScope.AllDepartmentsScope());

    /// <summary>Support/Coordinator (P05) — portée transverse.</summary>
    public static AccessProfile Coordinator(string id = "P05-SUP") =>
        new(id, Role.P05_Support, PermissionScope.AllDepartmentsScope());

    /// <summary>Contributeur Department (P04) borné à une Direction.</summary>
    public static AccessProfile Contributor(string departmentCode, string? id = null) =>
        new(id ?? $"P04-{departmentCode}", Role.P04_DEPT,
            PermissionScope.ForDepartments(Department.Of(departmentCode)));

    // --- Helper de création d'une demande via le vrai service (US-030). ---

    public RequestResult<EDataDoc.Modules.Requests.Domain.InputRequest> CreateRequest(
        AccessProfile actor, params string[] departmentCodes) =>
        CreateRequest(actor, FutureDeadline, ConfidentialityLevel.PublicInternal, departmentCodes);

    public RequestResult<EDataDoc.Modules.Requests.Domain.InputRequest> CreateRequest(
        AccessProfile actor, DateTimeOffset sendBy, ConfidentialityLevel classification, params string[] departmentCodes) =>
        Module.Creation.Create(actor, new CreateInputRequestCommand
        {
            MissionId = "MIS-001",
            Title = "Briefing note pour la visite",
            Deliverables = "Note de synthèse",
            Topic = "Relations bilatérales",
            TargetDepartmentCodes = departmentCodes,
            SendBy = sendBy,
            Classification = classification,
        });
}

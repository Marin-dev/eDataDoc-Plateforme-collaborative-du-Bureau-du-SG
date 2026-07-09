using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using Edatadoc.Access.Infrastructure;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Tests;

/// <summary>Double de test enregistrant les entrées d'audit BC-04 (adaptateur du port BC-10).</summary>
public sealed class RecordingDocumentsAuditSink : IDocumentsAuditSink
{
    public List<DocumentsAuditEntry> Entries { get; } = new();

    public void Record(DocumentsAuditEntry entry) => Entries.Add(entry);

    public bool Has(string evt, string outcome) => Entries.Any(e => e.Event == evt && e.Outcome == outcome);
    public bool HasDenied(string action) => Entries.Any(e => e.Event == action && e.Outcome == "Denied");
    public bool HasBlocked(string evt) => Entries.Any(e => e.Event == evt && e.Outcome == "Blocked");
}

/// <summary>Horloge déterministe (horodatage serveur figé) — SEC-REQ-17.</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>
/// Catalogue de Contributions configurable (double du port BC-03 — langage publié). Chaque descripteur
/// porte son statut R-CON-03 (Submitted + SelectableForAssembly) pour permettre la revalidation BC-04.
/// </summary>
public sealed class StubContributionCatalog : IContributionCatalog
{
    private readonly Dictionary<string, List<ContributionDescriptor>> _byMission = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ContributionDescriptor> _byId = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : simule l'indisponibilité du catalogue BC-03 (état Erreur — US-040/041).</summary>
    public bool SimulateUnavailable { get; set; }

    public ContributionDescriptor Add(
        string missionId, string contributionId, string department,
        bool submitted = true, bool selectable = true,
        ConfidentialityLevel classification = ConfidentialityLevel.Confidential,
        DocumentType? deliverableType = DocumentType.BriefingNote, string? deliverableLabel = "Note de synthèse",
        string? contentRef = null)
    {
        var descriptor = new ContributionDescriptor(
            ContributionRef.Of(contributionId), department, classification, submitted, selectable,
            deliverableType, deliverableLabel, contentRef ?? $"content://{contributionId}");
        if (!_byMission.TryGetValue(missionId, out var list))
            _byMission[missionId] = list = new List<ContributionDescriptor>();
        list.Add(descriptor);
        _byId[contributionId] = descriptor;
        return descriptor;
    }

    public IReadOnlyList<ContributionDescriptor> ForMission(MissionRef mission)
    {
        if (SimulateUnavailable) throw new DocumentsStoreUnavailableException();
        return _byMission.TryGetValue(mission.Value, out var list) ? list : Array.Empty<ContributionDescriptor>();
    }

    public bool TryGet(ContributionRef id, out ContributionDescriptor descriptor)
    {
        if (SimulateUnavailable) throw new DocumentsStoreUnavailableException();
        if (_byId.TryGetValue(id.Value, out var found)) { descriptor = found; return true; }
        descriptor = null!;
        return false;
    }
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

/// <summary>Fabrique de contexte de test : un DocumentsModule frais + doubles + profils simulés.</summary>
public sealed class TestContext
{
    public const string Mission = "MIS-001";

    public RecordingDocumentsAuditSink Audit { get; } = new();
    public FakeClock Clock { get; } = new();
    public StubContributionCatalog Catalog { get; } = new();
    public InMemoryFinalDocumentStore Store { get; } = new();
    public RecordingSignOffGateway SignOffGateway { get; } = new();
    // Fail-closed (R-G5-06 / DEC-0079) : le double refuse par défaut. On habilite explicitement la mission
    // nominale des scénarios ; les missions non listées (ex. "M9") restent refusées par défaut.
    public ConfigurableMissionAuthorization MissionAuth { get; } = new ConfigurableMissionAuthorization().Allow(Mission);
    public InMemoryConfidentialityPolicyStore Confidentiality { get; } = new();
    public AuthorizationMatrix Matrix { get; } = AuthorizationMatrix.Default();
    public DocumentsModule Module { get; }

    public TestContext(IFinalDocumentScanner? scanner = null, ILinkSchemePolicy? linkPolicy = null)
    {
        Module = new DocumentsModule(
            contributionCatalog: Catalog,
            audit: Audit,
            signOff: SignOffGateway,
            missionAuthorization: MissionAuth,
            authorizationMatrix: Matrix,
            confidentiality: Confidentiality,
            clock: Clock,
            documentStore: Store,
            scanner: scanner ?? new ConformanceFinalDocumentScanner(),
            idFactory: new SequentialDocumentIdFactory(),
            // US-046 : par défaut posture Production (https only) ; les tests NonProduction passent une politique relâchée.
            linkPolicy: linkPolicy);
    }

    // --- Profils simulés (rôle + portée BC-08). ---

    /// <summary>P03 DSG/Advisor — pivot DataDoc, portée transverse (assemble/uploade/marque/soumet).</summary>
    public static AccessProfile Advisor(string id = "P03-DSG") =>
        new(id, Role.P03_DSG, PermissionScope.AllDepartmentsScope());

    /// <summary>P01 SGL — consommateur mobile des documents finaux (US-061).</summary>
    public static AccessProfile Sgl(string id = "P01-SGL") =>
        new(id, Role.P01_SGL, PermissionScope.AllDepartmentsScope());

    /// <summary>P02 SGM — management SG, vue large (US-061).</summary>
    public static AccessProfile Sgm(string id = "P02-SGM") =>
        new(id, Role.P02_SGM, PermissionScope.AllDepartmentsScope());

    /// <summary>P04 DEPT — contributeur, NON habilité aux commandes BC-04 (cas Forbidden).</summary>
    public static AccessProfile Contributor(string departmentCode = "DEPT-A") =>
        new($"P04-{departmentCode}", Role.P04_DEPT, PermissionScope.ForDepartments(Department.Of(departmentCode)));

    /// <summary>P06 Mission/HR/Finance — habilitable au C3 via l'ACL (US-042/US-061 C3).</summary>
    public static AccessProfile MissionHrFinance(string id = "P06-FIN") =>
        new(id, Role.P06_MissionHRFinance, PermissionScope.AllDepartmentsScope());

    // --- Helpers de seed via les vrais services. ---

    /// <summary>Amorce N contributions retenables (Submitted + selectable) pour la mission par défaut.</summary>
    public string[] SeedContributions(int count = 3, ConfidentialityLevel classification = ConfidentialityLevel.Confidential,
        DocumentType type = DocumentType.BriefingNote, string department = "DEPT-A", string mission = Mission)
    {
        var ids = new string[count];
        for (var i = 0; i < count; i++)
        {
            var id = $"CON-{mission}-{i + 1}";
            Catalog.Add(mission, id, department, submitted: true, selectable: true, classification, type);
            ids[i] = id;
        }
        return ids;
    }

    /// <summary>
    /// Simule le retour d'approbation BC-05 (R-SGN-02) : marque une version signée dans le référentiel.
    /// Passe par le store (copy-on-read) : on lit l'agrégat, on le mute, on le ré-enregistre.
    /// </summary>
    public void MarkSigned(string finalDocId, string versionId)
    {
        if (!Store.TryGet(FinalDocId.Of(finalDocId), out var document))
            throw new InvalidOperationException("Document introuvable pour signature de test.");
        document.MarkVersionSigned(DocumentVersionId.Of(versionId));
        Store.Save(document);
    }

    /// <summary>Assemble un Final Document nominal (US-041) et renvoie l'accusé.</summary>
    public DocumentResult<FinalDocumentReceipt> Assemble(
        DocumentType type = DocumentType.BriefingNote, Grouping grouping = Grouping.ByType,
        string mission = Mission, params string[] contributionIds)
    {
        var ids = contributionIds.Length > 0 ? contributionIds : SeedContributions(mission: mission, type: type);
        return Module.Assembly.Assemble(Advisor(), new AssembleDocumentCommand
        {
            MissionId = mission,
            DocumentType = type,
            Grouping = grouping,
            ContributionIds = ids,
        });
    }
}

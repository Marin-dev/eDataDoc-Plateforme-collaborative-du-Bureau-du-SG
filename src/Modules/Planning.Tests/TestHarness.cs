using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Tests;

/// <summary>Double de test enregistrant les entrées d'audit BC-01 (adaptateur du port BC-10).</summary>
public sealed class RecordingPlanningAuditSink : IPlanningAuditSink
{
    public List<PlanningAuditEntry> Entries { get; } = new();

    public void Record(PlanningAuditEntry entry) => Entries.Add(entry);

    public bool Has(string evt, string outcome) =>
        Entries.Any(e => e.Event == evt && e.Outcome == outcome);

    public bool HasSecurityEvent(string detailContains) =>
        Entries.Any(e => e.Outcome == "Denied" && (e.Detail?.Contains(detailContains) ?? false));
}

/// <summary>Horloge déterministe (horodatage serveur figé) — SEC-REQ-17.</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 9, 0, 0, TimeSpan.Zero);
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

/// <summary>Fabrique de contexte de test : un PlanningModule frais + doubles + profils simulés.</summary>
public sealed class TestContext
{
    public RecordingPlanningAuditSink Audit { get; } = new();
    public FakeClock Clock { get; } = new();
    public InMemoryEngagementStore Store { get; } = new();
    public PlanningModule Module { get; }

    public TestContext(IReadOnlySet<Role>? restrictedCalendarGroup = null)
    {
        Module = new PlanningModule(
            Audit, Clock, Store,
            idFactory: null,
            visibility: null,
            restrictedCalendarGroup: restrictedCalendarGroup);
    }

    /// <summary>Profil simulé (rôle + portée transverse). La portée n'affecte pas BC-01 (agenda SG global).</summary>
    public static AccessProfile Profile(Role role) =>
        new(role.ToString(), role, PermissionScope.AllDepartmentsScope());

    /// <summary>Enregistre un engagement de test directement dans le store (état déjà validé).</summary>
    public Engagement Seed(
        string title,
        ConfidentialityLevel confidentiality,
        DateTimeOffset? start = null,
        DateTimeOffset? end = null,
        EngagementType type = EngagementType.Meeting)
    {
        var s = start ?? Clock.UtcNow;
        var e = end ?? s.AddHours(2);
        var engagement = EDataDoc.Modules.Planning.Domain.Engagement.Register(
            EDataDoc.Modules.Planning.Domain.EngagementId.Of($"SEED-{Guid.NewGuid():N}"),
            title, type, "France", "Paris",
            EDataDoc.Modules.Planning.Domain.DateRange.Create(s, e),
            confidentiality);
        Store.Save(engagement);
        return engagement;
    }
}

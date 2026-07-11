using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Tests;

/// <summary>Double de test enregistrant les entrées d'audit (adaptateur du port BC-10).</summary>
public sealed class RecordingAuditSink : IAccessAuditSink
{
    public List<AccessAuditEntry> Entries { get; } = new();
    public void Record(AccessAuditEntry entry) => Entries.Add(entry);

    public bool Has(string actionOrEvent, string outcome) =>
        Entries.Any(e => e.ActionOrEvent == actionOrEvent && e.Outcome == outcome);

    public bool HasDeniedWith(DenialReason reason) =>
        Entries.Any(e => e.Outcome == "Denied" && e.ReasonCode == reason.ToString());
}

/// <summary>Horloge déterministe (horodatage serveur figé).</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Environnement configurable ; peut simuler l'indisponibilité du service (US-093).</summary>
public sealed class FakeEnvironment : ISystemEnvironment
{
    public EnvironmentKind Kind { get; set; } = EnvironmentKind.NonProduction;
    public bool Unavailable { get; set; }

    public EnvironmentKind Resolve()
    {
        if (Unavailable)
            throw new InvalidOperationException("Service de configuration d'environnement indisponible.");
        return Kind;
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

/// <summary>Fabrique de contexte de test : un AccessModule frais + doubles.</summary>
public sealed class TestContext
{
    public RecordingAuditSink Audit { get; } = new();
    public FakeClock Clock { get; } = new();
    public FakeEnvironment Environment { get; } = new();
    public AccessModule Module { get; }

    public TestContext(EnvironmentKind env = EnvironmentKind.NonProduction)
    {
        Environment.Kind = env;
        Module = new AccessModule(Audit, Environment, Clock);
    }

    public AccessProfile Profile(string id)
    {
        Module.Profiles.TryGet(id, out var p);
        return p;
    }
}

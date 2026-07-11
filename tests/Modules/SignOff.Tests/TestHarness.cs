using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Tests;

/// <summary>Horloge serveur déterministe (horodatage figé, SEC-REQ-17).</summary>
public sealed class FakeServerClock : IServerClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}

/// <summary>
/// Double du journal d'audit (adaptateur du port BC-10) : append-only, idempotent sur la clé.
/// N'expose AUCUNE mutation/suppression (AB-11 impossible par construction — SEC-REQ-15 / R-AUD-01).
/// </summary>
public sealed class RecordingAuditSink : ISignOffAuditSink
{
    private readonly List<SignOffAuditRecord> _records = new();
    public IReadOnlyList<SignOffAuditRecord> Records => _records;

    public Task RecordAsync(SignOffAuditRecord record, CancellationToken cancellationToken = default)
    {
        // Idempotence exactly-once (rejeu outbox) : même clé ⇒ pas de doublon.
        if (_records.Any(r => r.IdempotencyKey == record.IdempotencyKey))
            return Task.CompletedTask;
        _records.Add(record);
        return Task.CompletedTask;
    }

    public bool Has(string eventCode) => _records.Any(r => r.EventCode == eventCode);
    public int Count(string eventCode) => _records.Count(r => r.EventCode == eventCode);
    public SignOffAuditRecord? Last(string eventCode) => _records.LastOrDefault(r => r.EventCode == eventCode);
}

/// <summary>Double du centre de notifications (adaptateur du port BC-09) : uniquement plateforme.</summary>
public sealed class RecordingNotificationPort : ISignOffNotificationPort
{
    private readonly List<SignOffNotification> _sent = new();
    public IReadOnlyList<SignOffNotification> Sent => _sent;

    public Task NotifyAsync(SignOffNotification notification, CancellationToken cancellationToken = default)
    {
        if (_sent.Any(n => n.IdempotencyKey == notification.IdempotencyKey))
            return Task.CompletedTask;
        _sent.Add(notification);
        return Task.CompletedTask;
    }

    public bool Has(string typeCode) => _sent.Any(n => n.TypeCode == typeCode);
}

/// <summary>Vérificateur de version figée (port BC-04) : configurable pour le cas d'abus « version inexistante ».</summary>
public sealed class StubFrozenVersionChecker : IFrozenVersionChecker
{
    public bool Result { get; set; } = true;
    public bool IsFreezableExistingVersion(SignOffTarget target) => Result;
}

/// <summary>Cloisonnement mission (port BC-08) configurable : refuse une mission précise (scénarios « non habilité »).</summary>
public sealed class ConfigurableMissionHabilitation : IMissionHabilitation
{
    public HashSet<string> DeniedMissions { get; } = new(StringComparer.Ordinal);
    public bool IsHabilitatedOnMission(ActorContext actor, string missionId) => !DeniedMissions.Contains(missionId);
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

    /// <summary>Vérifie qu'une action asynchrone lève l'exception attendue.</summary>
    public async Task Throws<TException>(string scenario, Func<Task> action) where TException : Exception
    {
        try
        {
            await action();
            Check(scenario, false);
        }
        catch (TException)
        {
            Check(scenario, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"    (exception inattendue : {ex.GetType().Name})");
            Check(scenario, false);
        }
    }

    public int Summary()
    {
        Console.WriteLine();
        Console.WriteLine($"---- Résultat : {_passed} PASS / {_failed} FAIL ----");
        return _failed == 0 ? 0 : 1;
    }
}

/// <summary>
/// Fabrique de contexte de test : un <see cref="SignOffModule"/> frais câblé sur des doubles
/// (audit / notifications / version figée / cloisonnement mission), avec l'horloge serveur figée.
/// </summary>
public sealed class TestContext
{
    public FakeServerClock Clock { get; } = new();
    public RecordingAuditSink Audit { get; } = new();
    public RecordingNotificationPort Notifications { get; } = new();
    public StubFrozenVersionChecker VersionChecker { get; } = new();
    public ConfigurableMissionHabilitation MissionHabilitation { get; } = new();
    public SignOffModule Module { get; }

    public TestContext()
    {
        var authorization = new RoleBasedSignOffAuthorization(MissionHabilitation);
        Module = new SignOffModule(
            audit: Audit,
            notifications: Notifications,
            versionChecker: VersionChecker,
            authorization: authorization,
            clock: Clock);
    }

    // --- Helpers de fabrication ---

    public static ActorContext Actor(string profileId, string role, string? display = null) =>
        ActorContext.FromTrustedSession(profileId, role, display);

    public static ActorContext P02 => Actor("prof-002", "P02", "Bureau du SG");
    public static ActorContext P03 => Actor("prof-003", "P03", "DSG Advisor");
    public static ActorContext P07 => Actor("prof-007", "P07", "Admin DataDoc");

    public static SignOffTarget FinalDoc(string id = "FD-1", string version = "v1", string mission = "M1") =>
        SignOffTarget.Create(SignOffTargetKind.FinalDocument, id, version, mission);

    public static SignOffTarget Package(string id = "PKG-1", string version = "v1", string mission = "M1") =>
        SignOffTarget.Create(SignOffTargetKind.MissionPackage, id, version, mission);
}

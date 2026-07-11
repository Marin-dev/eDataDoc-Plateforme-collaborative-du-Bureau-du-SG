using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using EDataDoc.Modules.Notifications.Infrastructure;

namespace EDataDoc.Modules.Notifications.Tests;

/// <summary>Horloge serveur déterministe (horodatage figé, avançable).</summary>
public sealed class FakeServerClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 2, 9, 0, 0, TimeSpan.Zero);

    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}

/// <summary>Double minimal du port d'audit d'accès BC-08 (non testé ici).</summary>
public sealed class NullAccessAuditSink : IAccessAuditSink
{
    public void Record(AccessAuditEntry entry)
    {
        // no-op : l'audit d'accès n'est pas le sujet des tests BC-09.
    }
}

/// <summary>Environnement non-production (l'auth simulée est autorisée pour construire les profils).</summary>
public sealed class NonProductionEnvironment : ISystemEnvironment
{
    public EnvironmentKind Resolve() => EnvironmentKind.NonProduction;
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

    /// <summary>Vérifie qu'une action lève l'exception attendue.</summary>
    public void Throws<TException>(string scenario, Action action) where TException : Exception
    {
        try
        {
            action();
            Check(scenario, false);
        }
        catch (TException)
        {
            Check(scenario, true);
        }
        catch
        {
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
/// Fabrique de contexte de test BC-09 : module Notifications (store in-memory) branché sur le contrat
/// transverse BC-08 RÉEL (AccessModule seedé) — profils et PermissionScope authentiques, ACL C3 réelle.
/// </summary>
public sealed class NotificationTestContext
{
    public AccessModule Access { get; }
    public FakeServerClock Clock { get; } = new();
    public InMemoryNotificationStore Store { get; } = new();
    public NotificationEmitter Emitter { get; }
    public NotificationCenterReader Reader { get; }
    public MarkNotificationReadService MarkRead { get; }

    public NotificationTestContext()
    {
        Access = new AccessModule(new NullAccessAuditSink(), new NonProductionEnvironment(), Clock);

        var policy = new ScopePermissionNotificationReadPolicy(Access.Confidentiality);
        Emitter = new NotificationEmitter(Store, Clock);
        Reader = new NotificationCenterReader(Store, policy);
        MarkRead = new MarkNotificationReadService(Store, policy, Clock);
    }

    /// <summary>Récupère un profil simulé seedé (P01..P07).</summary>
    public AccessProfile Profile(string id)
    {
        Access.Profiles.TryGet(id, out var p);
        return p;
    }

    /// <summary>Raccourci d'émission d'une notification (audience de portée par Department).</summary>
    public Task<NotificationAppendResult> EmitScope(
        string idempotencyKey,
        string typeCode,
        string missionId,
        string missionLabel,
        string boundedContext,
        string? ownerDepartment,
        ConfidentialityLevel confidentiality = ConfidentialityLevel.PublicInternal)
    {
        var dept = ownerDepartment is null ? null : Department.Of(ownerDepartment);
        return Emitter.EmitAsync(new EmitNotificationCommand(
            idempotencyKey, typeCode, missionId, missionLabel, boundedContext, dept, confidentiality));
    }
}

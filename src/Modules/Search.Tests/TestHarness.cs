using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Search.Application;
using EDataDoc.Modules.Search.Application.Ports;
using EDataDoc.Modules.Search.Domain;
using EDataDoc.Modules.Search.Infrastructure;

namespace EDataDoc.Modules.Search.Tests;

/// <summary>Horloge serveur déterministe (horodatage figé, avançable) — les timestamps d'audit sont serveur.</summary>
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
        // no-op : l'audit d'accès n'est pas le sujet des tests BC-07.
    }
}

/// <summary>Environnement non-production (l'auth simulée est autorisée pour construire les profils seedés).</summary>
public sealed class NonProductionEnvironment : ISystemEnvironment
{
    public EnvironmentKind Resolve() => EnvironmentKind.NonProduction;
}

/// <summary>
/// Double capturant du port d'audit de recherche BC-10 : mémorise les entrées journalisées pour vérifier
/// la journalisation (auteur, requête normalisée, nombre de résultats) et l'ABSENCE de contenu confidentiel.
/// </summary>
public sealed class CapturingSearchAuditSink : ISearchAuditSink
{
    public List<SearchAuditEntry> Entries { get; } = new();

    public void Record(SearchAuditEntry entry) => Entries.Add(entry);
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
/// Fabrique de contexte de test BC-07 : module Search (index in-memory) branché sur le contrat transverse
/// BC-08 RÉEL (AccessModule seedé) — profils, PermissionScope et ACL C3 AUTHENTIQUES. Le filtrage par
/// droits testé ici est donc celui de la garde réelle, pas d'une copie.
/// </summary>
public sealed class SearchTestContext
{
    public AccessModule Access { get; }
    public FakeServerClock Clock { get; } = new();
    public InMemorySearchIndexStore Index { get; } = new();
    public CapturingSearchAuditSink Audit { get; } = new();
    public SearchService Service { get; }

    public SearchTestContext()
    {
        Access = new AccessModule(new NullAccessAuditSink(), new NonProductionEnvironment(), Clock);
        var policy = new ScopeConfidentialitySearchPolicy(Access.Confidentiality);
        Service = new SearchService(Index, policy, Audit, Clock);
    }

    /// <summary>Récupère un profil simulé seedé (P01..P07).</summary>
    public AccessProfile Profile(string id)
    {
        Access.Profiles.TryGet(id, out var p);
        return p;
    }

    /// <summary>Amorce une entrée d'index (projection simulée depuis un BC producteur).</summary>
    public void Seed(
        string entryId,
        SearchKind kind,
        string title,
        string? ownerDepartment,
        ConfidentialityLevel confidentiality = ConfidentialityLevel.PublicInternal,
        string? missionRef = null,
        string sourceBc = "BC-06",
        bool authoritative = false,
        params string[] keywords)
    {
        var dept = ownerDepartment is null ? null : Department.Of(ownerDepartment);
        Index.Upsert(new SearchIndexEntry(
            entryId, kind, title, keywords, dept, confidentiality, missionRef, sourceBc, authoritative));
    }

    /// <summary>Raccourci d'exécution d'une recherche pour un profil donné.</summary>
    public SearchResults Search(string profileId, string rawTerm, int maxResults = SearchQuery.DefaultMaxResults)
        => Service.SearchAsync(Profile(profileId), new SearchQuery { RawTerm = rawTerm, MaxResults = maxResults })
            .GetAwaiter().GetResult();
}

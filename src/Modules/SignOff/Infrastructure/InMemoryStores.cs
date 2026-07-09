using System.Collections.Concurrent;
using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Infrastructure;

/// <summary>
/// Référentiel Sign-off en mémoire (tranche verticale + tests). L'adaptateur de production (EF Core /
/// Azure SQL, ADR-004) matérialisera l'aggregate et ses décisions **append-only** (aucune mise à jour
/// d'une décision existante). Ici, la persistance des décisions est garantie par l'immutabilité du VO
/// <see cref="ApprovalDecision"/> et par le fait qu'on ne réécrit jamais l'historique.
/// </summary>
public sealed class InMemorySignOffRepository : ISignOffRepository
{
    private readonly ConcurrentDictionary<string, SignOffProcess> _byId = new(StringComparer.Ordinal);

    public Task AddAsync(SignOffProcess signOff, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signOff);
        if (!_byId.TryAdd(signOff.SignOffId, signOff))
            throw new SignOffValidationException($"Un Sign-off existe déjà pour cette cible versionnée : {signOff.SignOffId}.");
        return Task.CompletedTask;
    }

    public Task SaveAsync(SignOffProcess signOff, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signOff);
        _byId[signOff.SignOffId] = signOff; // même instance (aggregate en mémoire)
        return Task.CompletedTask;
    }

    public Task<SignOffProcess?> GetAsync(string signOffId, CancellationToken cancellationToken = default)
    {
        _byId.TryGetValue(signOffId, out var s);
        return Task.FromResult<SignOffProcess?>(s);
    }

    public Task<IReadOnlyList<SignOffProcess>> FindByTargetAsync(SignOffTargetKind kind, string targetId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SignOffProcess> result = _byId.Values
            .Where(s => s.Target.Kind == kind && string.Equals(s.Target.TargetId, targetId, StringComparison.Ordinal))
            .OrderByDescending(s => s.Target.Version, StringComparer.Ordinal)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<SignOffProcess>> ListOpenAsync(CancellationToken cancellationToken = default)
    {
        // US-055 : Sign-off encore ouverts (Requested|InReview). Ordre déterministe et stable par SignOffId
        // (l'aggregate ne porte pas d'horodatage de création au MVP in-memory ; l'adaptateur EF Core futur
        // triera « plus anciens d'abord » sur une colonne temporelle indexée). Le filtrage « attend MA
        // décision » est appliqué en aval (PendingApprovalsReader) — ici, aucune règle d'autorisation.
        IReadOnlyList<SignOffProcess> result = _byId.Values
            .Where(s => s.State is SignOffState.Requested or SignOffState.InReview)
            .OrderBy(s => s.SignOffId, StringComparer.Ordinal)
            .ToList();
        return Task.FromResult(result);
    }
}

/// <summary>Store de configuration de profondeur en mémoire (US-092). Adaptateur réel = EF Core.</summary>
public sealed class InMemorySignOffConfigurationStore : ISignOffConfigurationStore
{
    private readonly ConcurrentDictionary<string, SignOffDepthConfiguration> _byScope = new(StringComparer.Ordinal);

    public Task<SignOffDepthConfiguration?> GetAsync(string scopeKey, CancellationToken cancellationToken = default)
    {
        _byScope.TryGetValue(scopeKey, out var c);
        return Task.FromResult<SignOffDepthConfiguration?>(c);
    }

    public Task SaveAsync(SignOffDepthConfiguration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _byScope[configuration.ScopeKey] = configuration;
        return Task.CompletedTask;
    }
}

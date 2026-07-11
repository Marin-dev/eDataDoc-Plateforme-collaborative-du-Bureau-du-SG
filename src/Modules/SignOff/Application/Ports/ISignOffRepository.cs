using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application.Ports;

/// <summary>
/// Persistance des aggregates <see cref="SignOff"/> (référentiel interne BC-05). Adaptateur réel =
/// EF Core / Azure SQL (post-scaffold) ; un store en mémoire couvre la tranche verticale et les tests.
/// </summary>
public interface ISignOffRepository
{
    Task AddAsync(SignOffProcess signOff, CancellationToken cancellationToken = default);

    Task SaveAsync(SignOffProcess signOff, CancellationToken cancellationToken = default);

    Task<SignOffProcess?> GetAsync(string signOffId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne les Sign-off portant sur une cible (tous statuts confondus), les plus récents d'abord.
    /// Sert à la garde de transmission (US-052) et à la règle « nouvelle version = nouveau Sign-off »
    /// (US-054) : on recherche un <c>Approved</c> sur la **version exacte**.
    /// </summary>
    Task<IReadOnlyList<SignOffProcess>> FindByTargetAsync(SignOffTargetKind kind, string targetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// US-055 : Sign-off encore OUVERTS (<c>Requested</c> | <c>InReview</c>), les plus anciens d'abord.
    /// NON filtré par acteur — le filtrage « attend MA décision » est appliqué en aval par le service
    /// applicatif (<see cref="PendingApprovalsReader"/>, garde d'autorisation SEC-REQ-05 / R-SGN-04). Sert
    /// de source unique aux inbox « Mes approbations » (US-055) et à la file de tâches (Contrat 2 / US-007).
    /// L'adaptateur EF Core futur ajoutera un index sur <c>State</c>.
    /// </summary>
    Task<IReadOnlyList<SignOffProcess>> ListOpenAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// PORT vers la vérification de la **version figée** (contrat BC-04, R-FIN-04). BC-05 s'assure, avant
/// de créer un Sign-off, que la cible référence une version **existante et figeable** (US-050, cas
/// d'abus « version inexistante / non figeable » → refus). L'adaptateur réel appartient à BC-04.
/// </summary>
public interface IFrozenVersionChecker
{
    /// <summary>Vrai si la cible référence une version existante et figeable (sinon la demande est refusée).</summary>
    bool IsFreezableExistingVersion(SignOffTarget target);
}

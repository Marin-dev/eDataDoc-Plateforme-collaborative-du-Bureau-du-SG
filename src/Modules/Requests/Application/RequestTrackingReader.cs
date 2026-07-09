using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>Filtre optionnel du suivi (US-036), validé côté serveur (paramètres contre une liste autorisée).</summary>
public sealed record TrackingFilter
{
    public DerivedDraftStatus? Status { get; init; }
    public string? DepartmentCode { get; init; }

    /// <summary>US-036 (R-AUDIT-09) : filtre par mission. Un identifiant hors périmètre ne fait apparaître AUCUNE
    /// ligne (cf. abuse case) — le filtrage par droits reste premier ; la mission n'est jamais un contournement.</summary>
    public string? MissionId { get; init; }
}

/// <summary>
/// Read model de suivi des demandes côté DataDoc/Coordinator (US-036). Projette, pour le périmètre
/// autorisé de l'utilisateur, l'état DÉRIVÉ de chaque Draft (reçu / en attente / soumis / en retard /
/// aucune contribution prévue / annulé). Filtrage SERVEUR RÉEL par droits (R-ACC) ; « en retard » dérivé
/// d'une échéance SERVEUR (jamais l'horloge client). Aucun contenu C2/C3 : métadonnées et statut seulement.
/// </summary>
public sealed class RequestTrackingReader
{
    private readonly IInputRequestStore _store;
    private readonly IContributionStore _contributions;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;

    public RequestTrackingReader(
        IInputRequestStore store, IContributionStore contributions, IRequestsAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _contributions = contributions ?? throw new ArgumentNullException(nameof(contributions));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public RequestResult<IReadOnlyList<TrackingItem>> Track(AccessProfile profile, TrackingFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (!RequestsCommandPolicy.CanTrackRequests(profile.Role))
            return RequestResult<IReadOnlyList<TrackingItem>>.Forbidden();

        IReadOnlyList<InputRequest> all;
        IReadOnlyList<Contribution> contributions;
        try
        {
            all = _store.All();
            // US-039 (R-COHSWEEP-01) : lu UNE fois puis indexé par Draft — le verdict de révision de la
            // contribution active est projeté par ligne (jamais recalculé : Contribution.ReviewStatus).
            contributions = _contributions.All();
        }
        catch (RequestsStoreUnavailableException) { return RequestResult<IReadOnlyList<TrackingItem>>.Unavailable(); }

        var latestReviewStatus = contributions
            .GroupBy(c => c.DraftId.Value, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(c => c.SubmittedAtUtc).Last().ReviewStatus,
                StringComparer.Ordinal);

        var now = _clock.UtcNow;
        var items = new List<TrackingItem>();
        foreach (var request in all)
        {
            // Mission (US-036) : filtre facultatif appliqué AU NIVEAU DEMANDE (après le filtrage par droits ci-dessous).
            // Un MissionId hors périmètre ne matchera aucune demande visible : jamais un contournement du cloisonnement.
            if (!string.IsNullOrWhiteSpace(filter?.MissionId) &&
                !string.Equals(filter!.MissionId, request.Mission?.Value, StringComparison.Ordinal))
                continue;

            // Périmètre autorisé (R-ACC) : les Departments ciblées que CET utilisateur peut voir. La progression
            // « n reçus / N ciblés » est calculée SUR CE PÉRIMÈTRE (aucune fuite de cibles hors périmètre).
            var visibleDrafts = request.Drafts
                .Where(d => RequestsCloisonnement.CoversDepartment(profile, d.Department))
                .ToList();
            if (visibleDrafts.Count == 0)
                continue;

            var target = visibleDrafts.Count;
            var received = visibleDrafts.Count(d =>
                d.Status == DraftStatus.Submitted || d.Status == DraftStatus.NoInputsIntended);

            foreach (var draft in visibleDrafts)
            {
                var status = DraftStatusProjection.Derive(draft.Status, request.SendBy, now);

                // Filtres validés côté serveur (US-036) : ignorés s'ils désignent un hors-périmètre.
                if (filter?.Status is { } wantStatus && status != wantStatus)
                    continue;
                if (!string.IsNullOrWhiteSpace(filter?.DepartmentCode) &&
                    !string.Equals(filter!.DepartmentCode, draft.Department.Code, StringComparison.Ordinal))
                    continue;

                items.Add(new TrackingItem(
                    request.Id.Value, draft.Id.Value, request.Title, draft.Department.Code,
                    status, request.SendBy.SendBy, request.Classification, request.Mission?.Value,
                    Received: received, Target: target,
                    // US-039 (R-COHSWEEP-01) : verdict de la contribution active (null si aucune) — jamais recalculé.
                    ReviewStatus: latestReviewStatus.TryGetValue(draft.Id.Value, out var rs) ? rs : null));
            }
        }

        _audit.Record(new RequestsAuditEntry(
            now, profile.ProfileId, "RequestTrackingViewed", null, null, "Recorded",
            Detail: $"Items={items.Count}"));

        // Tri par retard par défaut (Overdue en tête), puis par échéance croissante — US-036.
        var ordered = items
            .OrderByDescending(i => i.Status == DerivedDraftStatus.Overdue)
            .ThenBy(i => i.SendBy)
            .ToList();
        return RequestResult<IReadOnlyList<TrackingItem>>.Ok(ordered);
    }
}

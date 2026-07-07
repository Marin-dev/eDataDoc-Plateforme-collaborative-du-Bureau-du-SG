using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Read model du tableau de bord d'accueil « Mes tâches / demandes » (US-002, DEC-0014).
///
/// INTÉGRATION inter-BC (BC-03 ↔ BC-09) : agrège une projection EN LECTURE des demandes/drafts
/// (BC-03, source de vérité) ET des tâches issues du centre de notifications (BC-09) via le PORT
/// <see cref="INotificationTaskSource"/> — sans réécrire le centre de notifications. Le contenu est
/// STRICTEMENT filtré par droits côté serveur (R-ACC-03/06) sur les DEUX sources : aucune demande,
/// tâche, compteur ou libellé hors <c>PermissionScope</c> n'est matérialisé (pas de fuite inter-Department).
/// « En retard » dérive d'une échéance SERVEUR (jamais l'horloge client).
/// </summary>
public sealed class DashboardReader
{
    private readonly IInputRequestStore _store;
    private readonly INotificationTaskSource _notifications;
    private readonly IClock _clock;

    public DashboardReader(IInputRequestStore store, INotificationTaskSource notifications, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public RequestResult<IReadOnlyList<DashboardTaskItem>> MyTasks(AccessProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        // Accueil DataDoc/Coordinator (P03/P05) — US-002 personas. Refus neutre sinon.
        if (!RequestsCommandPolicy.CanTrackRequests(profile.Role))
            return RequestResult<IReadOnlyList<DashboardTaskItem>>.Forbidden();

        var now = _clock.UtcNow;
        var tasks = new List<DashboardTaskItem>();

        // Source 1 : demandes/drafts BC-03 (source de vérité). Filtre serveur par PermissionScope.
        IReadOnlyList<InputRequest> all;
        try { all = _store.All(); }
        catch (RequestsStoreUnavailableException) { return RequestResult<IReadOnlyList<DashboardTaskItem>>.Unavailable(); }

        foreach (var request in all)
        {
            foreach (var draft in request.Drafts)
            {
                if (!RequestsCloisonnement.CoversDepartment(profile, draft.Department))
                    continue;
                // Tâches « à traiter » : uniquement les lignes encore actives (Pending) ; les soumises,
                // closes ou annulées ne sont pas des tâches en attente.
                if (draft.Status != DraftStatus.Pending)
                    continue;

                var status = DraftStatusProjection.Derive(draft.Status, request.SendBy, now);
                tasks.Add(new DashboardTaskItem(
                    SourceId: draft.Id.Value,
                    Title: request.Title,
                    Origin: "InputRequest",
                    DepartmentCode: draft.Department.Code,
                    Status: status,
                    DueUtc: request.SendBy.SendBy,
                    Overdue: status == DerivedDraftStatus.Overdue,
                    Classification: request.Classification));
            }
        }

        // Source 2 : tâches issues des notifications plateforme (BC-09). Cloisonnement serveur RÉEL :
        // toute tâche portant une Department hors périmètre est EXCLUE (aucune confiance dans un aval).
        foreach (var note in _notifications.ForProfile(profile.ProfileId))
        {
            if (note.Department is not null && !RequestsCloisonnement.CoversDepartment(profile, note.Department))
                continue;

            tasks.Add(new DashboardTaskItem(
                SourceId: note.SourceId,
                Title: note.Title,
                Origin: "Notification",
                DepartmentCode: note.Department?.Code,
                Status: null,
                DueUtc: note.DueUtc,
                Overdue: note.DueUtc is { } due && now > due,
                Classification: note.Classification));
        }

        // Tri : en retard d'abord, puis par échéance croissante (les tâches sans échéance en dernier).
        var ordered = tasks
            .OrderByDescending(t => t.Overdue)
            .ThenBy(t => t.DueUtc ?? DateTimeOffset.MaxValue)
            .ToList();
        return RequestResult<IReadOnlyList<DashboardTaskItem>>.Ok(ordered);
    }
}

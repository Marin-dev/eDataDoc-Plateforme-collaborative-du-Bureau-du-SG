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

        // US-007 (contrat 2, §2.3) : refus par défaut AFFINÉ. TOUT profil authentifié obtient SES tâches
        // (sign-offs en attente de sa décision, invitations à décider, etc.) — la file « Mes tâches » de
        // l'accueil n'est plus vide pour P02/P04/P06. La Source 1 (demandes BC-03, suivi DataDoc) reste
        // calculée UNIQUEMENT pour les rôles de suivi (P03/P05, CanTrackRequests) : pour les autres, elle
        // est vide et seules les tâches de notification (Source 2) alimentent la file. Le cloisonnement
        // (CoversDepartment) reste appliqué inchangé sur les deux sources — aucune fuite (R-ACC-03/06).
        var canTrackRequests = RequestsCommandPolicy.CanTrackRequests(profile.Role);
        // US-002 (correctif cohérence) : le CONTRIBUTEUR Department (P04) a lui aussi une Source 1 — SES
        // demandes d'inputs À TRAITER (drafts Pending) de sa Direction. L'accueil P04 promet « Les demandes
        // d'inputs adressées à votre Direction apparaissent ici » ; sans cette source, « Mes tâches » restait
        // vide alors que le Request Centre listait des demandes réelles. Cloisonné à la portée du profil comme
        // pour les rôles de suivi — aucune fuite inter-Direction, aucun impact sur P02/P03/P05.
        var canSeeContributorRequests = RequestsCommandPolicy.CanContribute(profile.Role);

        var now = _clock.UtcNow;
        var tasks = new List<DashboardTaskItem>();

        // Source 1 : demandes/drafts BC-03 (source de vérité). Filtre serveur par PermissionScope.
        // Alimentée pour les rôles de suivi (P03/P05, toute la Direction) ET pour le contributeur (P04, SES
        // drafts à traiter). Pour les autres rôles, elle n'est même pas lue (seule la Source 2 les alimente).
        if (canTrackRequests || canSeeContributorRequests)
        {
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
                    // closes ou annulées ne sont pas des tâches en attente. Même définition pour le suivi
                    // DataDoc (P03/P05) et pour le contributeur (P04) : un draft en attente de SA contribution.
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
                        Classification: request.Classification,
                        Kind: "InputRequest"));
                }
            }
        }

        // Source 2 : tâches issues des notifications plateforme (BC-09). Cloisonnement serveur RÉEL :
        // toute tâche portant une Department hors périmètre est EXCLUE (aucune confiance dans un aval).
        // Le Kind + le MissionId portés par la tâche permettent au front de router vers l'écran exact
        // (sign-off → SignOffPanel, invitation → décision d'engagement) sans cul-de-sac (US-007/US-008).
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
                Classification: note.Classification,
                Kind: note.Kind,
                MissionId: note.MissionId));
        }

        // Tri : en retard d'abord, puis par échéance croissante (les tâches sans échéance en dernier).
        var ordered = tasks
            .OrderByDescending(t => t.Overdue)
            .ThenBy(t => t.DueUtc ?? DateTimeOffset.MaxValue)
            .ToList();
        return RequestResult<IReadOnlyList<DashboardTaskItem>>.Ok(ordered);
    }
}

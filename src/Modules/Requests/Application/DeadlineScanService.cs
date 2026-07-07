using Edatadoc.Access.Application;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Service applicatif US-037 (R-AUDIT-09) : détection des échéances APPROCHANTES et émission de
/// <see cref="RequestsNotificationCodes.RequestDeadlineApproaching"/> vers le centre de notifications
/// plateforme (BC-09, DEC-0015 — jamais d'e-mail externe).
///
/// « Approche » = fenêtre <c>[SendBy - <see cref="ApproachingWindow"/>, SendBy)</c> évaluée à l'horloge
/// SERVEUR (jamais le client). Un Draft déjà passé son échéance relève d'« en retard / Overdue » (dérivé
/// serveur, US-036), pas d'« approchante » : il n'est pas re-notifié ici. Seuls les Drafts NON soumis
/// (<see cref="DraftStatus.Pending"/>) sont concernés.
///
/// IDEMPOTENCE — « une seule fois par draft/fenêtre » : la notification porte une clé DÉTERMINISTE
/// (<c>deadline-approaching-{draftId}-{sendByTicks}</c>). L'émetteur BC-09 dédoublonne par clé
/// (exactly-once, même contrat que l'outbox) : rejouer le balayage produit la MÊME clé et n'émet donc
/// qu'une fois. Le service ne conserve aucun état ; l'idempotence est portée par la clé.
///
/// Autorisation : ce service est un DÉCLENCHEUR SYSTÈME (pas une action utilisateur) — il ne prend aucun
/// <see cref="AccessProfile"/> ; l'adressage/cloisonnement des notifications reste porté par BC-09
/// (audience de la <see cref="Department"/> propriétaire, C3 → habilitation requise côté BC-09).
/// Le libellé ne divulgue aucun contenu sensible (R-NOT-01, SEC-REQ-25).
/// </summary>
public sealed class DeadlineScanService
{
    /// <summary>Fenêtre d'approche : une échéance à moins de 2 jours (non encore dépassée) est « approchante ».</summary>
    public static readonly TimeSpan ApproachingWindow = TimeSpan.FromDays(2);

    private readonly IInputRequestStore _requests;
    private readonly IRequestsNotificationPort _notifications;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;

    public DeadlineScanService(
        IInputRequestStore requests, IRequestsNotificationPort notifications, IRequestsAuditSink audit, IClock clock)
    {
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Balaye toutes les demandes et émet une notification « échéance approchante » pour chaque Draft
    /// encore <see cref="DraftStatus.Pending"/> dont l'échéance entre dans la fenêtre d'approche.
    /// Renvoie le nombre d'émissions (avant dédoublonnage BC-09). Store indisponible → 0 (best-effort,
    /// aucun échec propagé au déclencheur).
    /// </summary>
    public int ScanAndNotify()
    {
        var now = _clock.UtcNow;

        IReadOnlyList<InputRequest> all;
        try { all = _requests.All(); }
        catch (RequestsStoreUnavailableException) { return 0; }

        var emitted = 0;
        foreach (var request in all)
        {
            var sendBy = request.SendBy.SendBy;

            // Fenêtre d'approche : [SendBy - window, SendBy). Avant → trop tôt ; à/après SendBy → Overdue (US-036).
            var lowerBound = sendBy - ApproachingWindow;
            if (now < lowerBound || now >= sendBy)
                continue;

            foreach (var draft in request.Drafts)
            {
                if (draft.Status != DraftStatus.Pending)
                    continue; // Soumis / « no inputs » / annulé → aucune relance d'échéance.

                _notifications.Emit(new RequestNotification(
                    // Clé STABLE par draft + échéance → exactly-once (une seule fois par draft/fenêtre).
                    IdempotencyKey: $"deadline-approaching-{draft.Id.Value}-{sendBy.UtcTicks}",
                    TypeCode: RequestsNotificationCodes.RequestDeadlineApproaching,
                    // Regroupement RUX6 = mission si présente, sinon identité de la demande.
                    MissionId: request.Mission?.Value ?? request.Id.Value,
                    MissionLabel: request.Title,
                    // Cloisonnement porté par BC-09 : audience de la Department propriétaire (aucun destinataire nominal).
                    OwnerDepartment: draft.Department,
                    Confidentiality: request.Classification));
                emitted++;
            }
        }

        if (emitted > 0)
        {
            _audit.Record(new RequestsAuditEntry(
                now, "system", "RequestDeadlineApproachingScanned", null, null, "Recorded",
                Detail: $"Emitted={emitted}"));
        }

        return emitted;
    }
}

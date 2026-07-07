using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Commande de soumission d'une contribution (US-032). Contenu inline (texte neutralisé) et/ou pièces
/// jointes Office (contrôlées avant stockage). Sujets proposés bornés à 5. Aucun horodatage/auteur client.
/// </summary>
public sealed record SubmitContributionCommand
{
    public required string DraftId { get; init; }
    public string? InlineContent { get; init; }
    public IReadOnlyList<IncomingAttachment> Attachments { get; init; } = Array.Empty<IncomingAttachment>();
    public IReadOnlyList<string> ProposedTopics { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Service applicatif US-032 : complète et soumet une contribution. Autorisation SERVEUR (P04 rattaché
/// à la Department du Draft), contrôle antimalware/conformité des pièces jointes AVANT stockage
/// (SEC-REQ-20, AB-07), neutralisation du texte (SEC-REQ-19), borne de 5 sujets, transition
/// Pending → Submitted (R-CON-01), héritage de classification, accusé de réception, journalisation.
/// </summary>
public sealed class SubmitContributionService
{
    private readonly IInputRequestStore _requests;
    private readonly IContributionStore _contributions;
    private readonly IAttachmentScanner _scanner;
    private readonly IRequestIdFactory _ids;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;
    private readonly IRequestsNotificationPort _notifications;

    public SubmitContributionService(
        IInputRequestStore requests, IContributionStore contributions, IAttachmentScanner scanner,
        IRequestIdFactory ids, IRequestsAuditSink audit, IClock clock,
        IRequestsNotificationPort? notifications = null)
    {
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        _contributions = contributions ?? throw new ArgumentNullException(nameof(contributions));
        _scanner = scanner ?? throw new ArgumentNullException(nameof(scanner));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _notifications = notifications ?? NoOpRequestsNotificationPort.Instance;
    }

    public RequestResult<ContributionReceipt> Submit(AccessProfile actor, SubmitContributionCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation serveur : rôle contributeur (P04).
        if (!RequestsCommandPolicy.CanContribute(actor.Role))
        {
            AuditDenied(actor, null, command.DraftId, "SubmitContribution");
            return RequestResult<ContributionReceipt>.Forbidden();
        }

        DraftId draftId;
        try { draftId = DraftId.Of(command.DraftId); }
        catch (RequestsValidationException ex) { return RequestResult<ContributionReceipt>.Invalid(ex.Field, ex.Message); }

        LocatedDraft? located;
        try { located = RequestsLocator.FindDraft(_requests, draftId); }
        catch (RequestsStoreUnavailableException) { return RequestResult<ContributionReceipt>.Unavailable(); }

        if (located is null)
            return RequestResult<ContributionReceipt>.NotFound();

        // 2. Cloisonnement : le contributeur doit être rattaché à la Department du Draft (R-INP-06).
        // Refus NEUTRE (404) et non 403 : un Draft absent (ci-dessus) et un Draft existant hors périmètre
        // renvoient la MÊME réponse — aucun oracle d'existence (AB-01 / ADR-015). La tentative reste
        // journalisée côté serveur (qui/quand/ressource/verdict=Denied).
        if (!RequestsCloisonnement.CoversDepartment(actor, located.Draft.Department))
        {
            AuditDenied(actor, located.Request.Id.Value, located.Draft.Id.Value, "SubmitContribution");
            return RequestResult<ContributionReceipt>.NotFound();
        }

        var request = located.Request;
        var draft = located.Draft;

        // 3. Contrôle antimalware / conformité des pièces jointes AVANT toute mutation (SEC-REQ-20, AB-07).
        var scanned = new List<AttachmentRef>();
        foreach (var incoming in command.Attachments)
        {
            var verdict = _scanner.Scan(incoming);
            if (!verdict.Accepted)
            {
                _audit.Record(new RequestsAuditEntry(
                    _clock.UtcNow, actor.ProfileId, "ContributionAttachmentBlocked", request.Id.Value,
                    draft.Id.Value, "Blocked", Detail: $"Reason={verdict.Reason};File={incoming.Filename}"));
                // Rejet avant stockage ; la Contribution n'est PAS créée ; le Draft reste Pending.
                return RequestResult<ContributionReceipt>.Invalid(
                    "attachment", "Pièce jointe refusée (format non autorisé ou fichier non conforme).");
            }
            scanned.Add(new AttachmentRef(
                incoming.Filename, incoming.ContentType, incoming.ContentRef, request.Classification));
        }

        // 4. Contenu : au moins un contenu inline OU une pièce jointe (neutralisation du texte).
        string? inline;
        try { inline = RequestsText.SanitizeOptional(command.InlineContent, "content"); }
        catch (RequestsValidationException ex) { return RequestResult<ContributionReceipt>.Invalid(ex.Field, ex.Message); }

        if (inline is null && scanned.Count == 0)
            return RequestResult<ContributionReceipt>.Invalid("content", "La contribution doit porter un contenu ou un fichier.");

        // 5. Sujets proposés (borne de 5) + transition Pending → Submitted (R-CON-01).
        try
        {
            draft.SetProposedTopics(command.ProposedTopics);
            draft.Submit();
        }
        catch (RequestsValidationException ex)
        {
            // Un Draft déjà Submitted (ou non Pending) ne recrée pas de Contribution (US-032 invariant).
            return ex.Field == "DraftStatus"
                ? RequestResult<ContributionReceipt>.Conflict(ex.Message)
                : RequestResult<ContributionReceipt>.Invalid(ex.Field, ex.Message);
        }

        var contribution = Contribution.Submit(
            ContributionId.Of(_ids.NewContributionId()),
            draft.Id, request.Id, draft.Department,
            submittedContentRef: inline ?? scanned[0].ContentRef,
            classification: request.Classification,
            submittedAtUtc: _clock.UtcNow,
            attachments: scanned);

        // 6. Persistance (draft muté + contribution). État Erreur si indisponible.
        try
        {
            _requests.Save(request);
            _contributions.Save(contribution);
        }
        catch (RequestsStoreUnavailableException)
        {
            return RequestResult<ContributionReceipt>.Unavailable();
        }

        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ContributionSubmitted", request.Id.Value, draft.Id.Value,
            "Recorded", Detail: $"Contribution={contribution.Id.Value}"));

        // Émission plateforme (BC-09) : « contribution soumise » vers le pilote DataDoc (US-005/037). Idempotent.
        // Cloisonnée à la Department de la contribution (le pivot P03, portée transverse, la reçoit). R-NOT-01.
        _notifications.Emit(new RequestNotification(
            IdempotencyKey: $"contrib-{contribution.Id.Value}-submitted",
            TypeCode: RequestsNotificationCodes.ContributionSubmitted,
            MissionId: request.Mission?.Value ?? request.Id.Value,
            MissionLabel: null,
            OwnerDepartment: draft.Department,
            Confidentiality: request.Classification));

        var receipt = new ContributionReceipt(
            contribution.Id.Value, draft.Id.Value, request.Id.Value, contribution.SubmittedAtUtc,
            Overdue: request.SendBy.IsOverdue(_clock.UtcNow));
        return RequestResult<ContributionReceipt>.Ok(receipt);
    }

    private void AuditDenied(AccessProfile actor, string? requestId, string? draftId, string action) =>
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, requestId, draftId, "Denied", "SecurityEvent:Unauthorized"));
}

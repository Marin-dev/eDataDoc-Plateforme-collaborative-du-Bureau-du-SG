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

    /// <summary>
    /// Lien/chemin de fichier source OPTIONNEL (US-046 / DEC-0109) : chemin local en dev, URL SharePoint
    /// en prod. Validé (liste blanche de schémas) puis stocké tel quel. Null/vide = aucun lien.
    /// </summary>
    public string? SourceFileLink { get; init; }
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
    private readonly ILinkSchemePolicy _linkPolicy;
    private readonly IAttachmentContentStore _contentStore;

    public SubmitContributionService(
        IInputRequestStore requests, IContributionStore contributions, IAttachmentScanner scanner,
        IRequestIdFactory ids, IRequestsAuditSink audit, IClock clock,
        IRequestsNotificationPort? notifications = null, ILinkSchemePolicy? linkPolicy = null,
        IAttachmentContentStore? contentStore = null)
    {
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        _contributions = contributions ?? throw new ArgumentNullException(nameof(contributions));
        _scanner = scanner ?? throw new ArgumentNullException(nameof(scanner));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _notifications = notifications ?? NoOpRequestsNotificationPort.Instance;
        // US-046 : défaut fail-safe (https only) si le host ne fournit pas de politique (posture Production).
        _linkPolicy = linkPolicy ?? FixedLinkSchemePolicy.ProductionDefault;
        // ADR-039 : défaut FAIL-CLOSED (Production ne stocke aucun octet — DEC-0077) si le host n'en fournit pas.
        _contentStore = contentStore ?? NullAttachmentContentStore.Instance;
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
            // US-094 / ADR-034 : la taille (IncomingAttachment.SizeBytes) est portée sur l'AttachmentRef pour
            // l'aperçu de contrôle (métadonnées). ContentRef reste interne (jamais surfacé en lien — US-046).
            // ADR-039 (POC content store) : si les OCTETS réels sont fournis (base64) ET seulement APRÈS un
            // scan antimalware ACCEPTÉ, on persiste le contenu keyé par la référence interne. Le store est
            // NO-OP fail-closed en Production (DEC-0077) : `stored` reste false → métadonnées seules. Un
            // base64 invalide est ignoré (le fichier reste métadonnées seules) — jamais un échec de soumission.
            var stored = false;
            if (!string.IsNullOrEmpty(incoming.ContentBase64) && TryDecode(incoming.ContentBase64, out var bytes))
            {
                _contentStore.Put(incoming.ContentRef, bytes, incoming.ContentType);
                stored = _contentStore.TryGet(incoming.ContentRef, out _); // confirmé stocké (false en Production)
            }
            scanned.Add(new AttachmentRef(
                incoming.Filename, incoming.ContentType, incoming.ContentRef, request.Classification,
                incoming.SizeBytes, HasStoredContent: stored));
        }

        // 4. Contenu inline OPTIONNEL (neutralisation du texte).
        string? inline;
        try { inline = RequestsText.SanitizeOptional(command.InlineContent, "content"); }
        catch (RequestsValidationException ex) { return RequestResult<ContributionReceipt>.Invalid(ex.Field, ex.Message); }

        // 4bis. Lien/chemin de fichier OPTIONNEL (US-046 / DEC-0109) : validation de schéma AVANT stockage
        //       (liste blanche https, + file/UNC en NonProduction via le composition root). Un schéma
        //       dangereux (javascript:/data:/vbscript:) ou hors liste est REJETÉ (422) et n'est jamais stocké.
        //       Validé AVANT la garde de recevabilité pour qu'un lien source SEUL soit une contribution valide.
        var linkCheck = SourceFileLinkValidator.Validate(command.SourceFileLink, _linkPolicy);
        if (!linkCheck.Accepted)
            return RequestResult<ContributionReceipt>.Invalid("sourceFileLink", linkCheck.RejectionReason!);
        var sourceFileLink = linkCheck.Value; // accepté → stocké tel quel (null si aucun lien)

        // 4ter. Recevabilité (R-CON-01, décision domaine IM5) : une contribution est recevable dès qu'elle
        //        porte AU MOINS UN input parmi { contenu inline, pièce(s) jointe(s), lien source }. Un lien
        //        source valide SEUL suffit désormais (l'input EST le fichier pointé — US-046). Tout vide → 422.
        if (inline is null && scanned.Count == 0 && sourceFileLink is null)
            return RequestResult<ContributionReceipt>.Invalid(
                "content", "La contribution doit porter un contenu, un fichier ou un lien source.");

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
            // IM5 : ordre de repli du contenu de référence — texte inline, sinon 1re pièce jointe, sinon le
            // lien source (garanti non nul ici par la garde de recevabilité 4ter : au moins un des trois existe).
            submittedContentRef: inline ?? (scanned.Count > 0 ? scanned[0].ContentRef : sourceFileLink!),
            classification: request.Classification,
            submittedAtUtc: _clock.UtcNow,
            attachments: scanned,
            sourceFileLink: sourceFileLink);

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

        // US-046 : journaliser la SAISIE du lien (qui/quand/quelle entité) — jamais le contenu pointé.
        if (sourceFileLink is not null)
            _audit.Record(new RequestsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ContributionLinkSet", request.Id.Value, draft.Id.Value,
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
            Overdue: request.SendBy.IsOverdue(_clock.UtcNow),
            // US-046 : le lien accepté est renvoyé (tel quel) pour affichage immédiat en lien ouvrable sûr.
            SourceFileLink: contribution.SourceFileLink);
        return RequestResult<ContributionReceipt>.Ok(receipt);
    }

    private void AuditDenied(AccessProfile actor, string? requestId, string? draftId, string action) =>
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, requestId, draftId, "Denied", "SecurityEvent:Unauthorized"));

    /// <summary>Décode un base64 en octets. Renvoie <c>false</c> (sans lever) si l'entrée est malformée.</summary>
    private static bool TryDecode(string base64, out byte[] bytes)
    {
        try
        {
            bytes = Convert.FromBase64String(base64);
            return true;
        }
        catch (FormatException)
        {
            bytes = Array.Empty<byte>();
            return false;
        }
    }
}

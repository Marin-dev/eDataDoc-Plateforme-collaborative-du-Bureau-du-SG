using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;
using EDataDoc.Modules.Requests.Infrastructure;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// APERÇU IN-APP DU CONTENU RÉEL d'une contribution (ADR-039, POC). Deux lectures GARDÉES :
/// (1) <see cref="GetPreview"/> — texte intégral + métadonnées des pièces jointes AVEC indicateur/URI de
/// contenu prévisualisable ; (2) <see cref="GetAttachmentContent"/> — les OCTETS réels d'une pièce jointe
/// (relus du content store), pour rendu in-app par le visualiseur E4.
///
/// Sécurité : autorisation SERVEUR réelle réutilisant les gardes existantes de BC-03 —
/// <see cref="RequestsCommandPolicy.CanPreviewContribution"/> (P03 DataDoc, ou P04 contributeur RATTACHÉ à
/// la Direction du Draft, comme la lecture du Request Centre) + cloisonnement
/// <see cref="RequestsCloisonnement.CoversDepartment"/>. Hors périmètre / inexistant / index invalide →
/// <b>refus NEUTRE 404</b> (non-divulgation, aucun oracle — AB-01). Consultation journalisée append-only
/// (qui/quand/quelle contribution + classification) — jamais le contenu lui-même. Le <c>ContentRef</c>
/// interne n'est JAMAIS exposé : l'adressage se fait par identité de contribution + index de pièce jointe.
/// Aucun appel binaire externe (résidence des données G0 q8) ; les octets viennent du content store POC.
/// </summary>
public sealed class ContributionContentReader
{
    private readonly IInputRequestStore _requests;
    private readonly IContributionStore _contributions;
    private readonly IAttachmentContentStore _contentStore;
    private readonly IRequestsAuditSink _audit;
    private readonly IClock _clock;

    public ContributionContentReader(
        IInputRequestStore requests, IContributionStore contributions,
        IAttachmentContentStore contentStore, IRequestsAuditSink audit, IClock clock)
    {
        _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        _contributions = contributions ?? throw new ArgumentNullException(nameof(contributions));
        _contentStore = contentStore ?? throw new ArgumentNullException(nameof(contentStore));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Aperçu d'une contribution : texte intégral neutralisé + pièces jointes (métadonnées + indicateur/URI
    /// de contenu prévisualisable). Garde d'accès serveur (rôle habilité + cloisonnement Department). Une
    /// contribution introuvable OU hors périmètre renvoie le MÊME 404 neutre (aucun oracle). Consultation
    /// journalisée. AUCUN <c>ContentRef</c> exposé.
    /// </summary>
    public RequestResult<ContributionPreview> GetPreview(AccessProfile actor, string contributionId)
    {
        var located = Locate(actor, contributionId, "PreviewContribution", out var contribution);
        if (located is not null)
            return RequestResult<ContributionPreview>.From(located.Value);

        // Journalisation de la consultation (qui/quand/quelle contribution + classification) — jamais le contenu.
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ContributionPreviewOpened", contribution!.RequestId.Value,
            contribution.DraftId.Value, "Recorded",
            Detail: $"Contribution={contribution.Id.Value};Classification={contribution.Classification}"));

        var attachments = new List<PreviewAttachment>();
        for (var index = 0; index < contribution.Attachments.Count; index++)
        {
            var a = contribution.Attachments[index];
            // Contenu réellement prévisualisable = marqué stocké ET encore présent dans le content store
            // (double contrôle : un marqueur d'un état antérieur/rehydraté ne survit pas au redémarrage POC).
            var previewable = a.HasStoredContent && _contentStore.TryGet(a.ContentRef, out _);
            attachments.Add(new PreviewAttachment(
                Filename: a.Filename,
                ContentType: a.ContentType,
                SizeBytes: 0, // la taille n'est pas portée sur AttachmentRef dans cette base (métadonnée non critique).
                IsPreviewable: previewable,
                // URI GARDÉE : jamais le ContentRef interne — l'index positionnel adresse la pièce jointe.
                PreviewContentUri: previewable
                    ? $"/api/v1/contributions/{contribution.Id.Value}/attachments/{index}/content"
                    : null));
        }

        return RequestResult<ContributionPreview>.Ok(new ContributionPreview(
            ContributionId: contribution.Id.Value,
            DepartmentCode: contribution.Department.Code,
            Classification: contribution.Classification,
            FullContent: contribution.SubmittedContentRef,
            Attachments: attachments));
    }

    /// <summary>
    /// Renvoie les OCTETS réels d'une pièce jointe (ADR-039) pour rendu in-app. MÊME garde que
    /// <see cref="GetPreview"/>. Index hors bornes → 404 neutre (aucun oracle). Aucun octet stocké
    /// (Production fail-closed, ou pièce sans contenu) → 404 neutre. Consultation journalisée.
    /// </summary>
    public RequestResult<StoredAttachmentContent> GetAttachmentContent(
        AccessProfile actor, string contributionId, int attachmentIndex)
    {
        var located = Locate(actor, contributionId, "DownloadAttachment", out var contribution);
        if (located is not null)
            return RequestResult<StoredAttachmentContent>.From(located.Value);

        if (attachmentIndex < 0 || attachmentIndex >= contribution!.Attachments.Count)
            return RequestResult<StoredAttachmentContent>.NotFound(); // index invalide = 404 neutre (aucun oracle)

        var attachment = contribution.Attachments[attachmentIndex];
        if (!attachment.HasStoredContent || !_contentStore.TryGet(attachment.ContentRef, out var stored))
            return RequestResult<StoredAttachmentContent>.NotFound(); // aucun octet (Production fail-closed / pas de contenu)

        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "AttachmentContentDownloaded", contribution.RequestId.Value,
            contribution.DraftId.Value, "Recorded",
            Detail: $"Contribution={contribution.Id.Value};Attachment={attachmentIndex};Classification={contribution.Classification}"));

        // Renvoie les octets avec le NOM DE FICHIER réel de la pièce jointe (le store ne le connaît pas forcément).
        return RequestResult<StoredAttachmentContent>.Ok(
            new StoredAttachmentContent(stored.Bytes, attachment.ContentType, attachment.Filename));
    }

    /// <summary>
    /// Localise la contribution ET applique la garde d'accès (rôle + cloisonnement). Retourne <c>null</c>
    /// (succès de la garde) avec <paramref name="contribution"/> renseignée, ou un échec (403/404/503) à
    /// propager. Un refus est journalisé côté serveur. Le refus hors périmètre est NEUTRE (404).
    /// </summary>
    private FailureKind? Locate(AccessProfile actor, string contributionId, string action, out Contribution? contribution)
    {
        ArgumentNullException.ThrowIfNull(actor);
        contribution = null;

        // 1. Autorisation SERVEUR : rôle habilité à consulter le contenu (P03 DataDoc / P04 contributeur).
        if (!RequestsCommandPolicy.CanPreviewContribution(actor.Role))
        {
            AuditDenied(actor, null, null, action);
            return FailureKind.Forbidden;
        }

        ContributionId cid;
        try { cid = ContributionId.Of(contributionId); }
        catch (RequestsValidationException) { return FailureKind.NotFound; } // id invalide indistinct d'un introuvable

        IReadOnlyList<Contribution> all;
        try { all = _contributions.All(); }
        catch (RequestsStoreUnavailableException) { return FailureKind.Unavailable; }

        var found = all.FirstOrDefault(c => c.Id.Value == cid.Value);
        if (found is null)
            return FailureKind.NotFound; // non-divulgation : introuvable = 404 neutre

        // 2. Cloisonnement Department : hors périmètre → refus NEUTRE 404 (non-divulgation), tentative journalisée.
        if (!RequestsCloisonnement.CoversDepartment(actor, found.Department))
        {
            AuditDenied(actor, found.RequestId.Value, found.DraftId.Value, action);
            return FailureKind.NotFound;
        }

        contribution = found;
        return null; // garde franchie
    }

    private void AuditDenied(AccessProfile actor, string? requestId, string? draftId, string action) =>
        _audit.Record(new RequestsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, requestId, draftId, "Denied", "SecurityEvent:Unauthorized"));
}

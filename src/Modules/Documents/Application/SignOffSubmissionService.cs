using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>
/// Service applicatif US-044 [int. BC-05] : figer la version soumise au sign-off. Le figement (immuabilité,
/// R-FIN-04) est réalisé par le DOMAINE (pas seulement l'UI) : une fois soumise, la version ne peut plus
/// être éditée ; toute modification passe par une nouvelle version, qui invalide le sign-off en cours
/// (R-SGN-03, AB-04). BC-04 fige PUIS notifie BC-05 via le port <c>ISignOffGateway</c> — il ne réécrit PAS
/// le workflow d'approbation (contrat possédé par la lane BC-05). Aucun acteur ne peut « défiger ».
/// </summary>
public sealed class SignOffSubmissionService
{
    private readonly IFinalDocumentStore _store;
    private readonly IMissionAuthorization _missionAuth;
    private readonly ISignOffGateway _signOff;
    private readonly IDocumentsAuditSink _audit;
    private readonly IClock _clock;

    public SignOffSubmissionService(
        IFinalDocumentStore store, IMissionAuthorization missionAuth, ISignOffGateway signOff,
        IDocumentsAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _missionAuth = missionAuth ?? throw new ArgumentNullException(nameof(missionAuth));
        _signOff = signOff ?? throw new ArgumentNullException(nameof(signOff));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Fige la version faisant foi courante et la soumet au sign-off (US-044).</summary>
    public DocumentResult<FinalDocumentVersionView> SubmitForSignOff(AccessProfile actor, string finalDocId, string versionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!DocumentsCommandPolicy.CanSubmitForSignOff(actor.Role))
        {
            AuditDenied(actor, null, "SubmittedForSignOff");
            return DocumentResult<FinalDocumentVersionView>.Forbidden();
        }

        FinalDocId docId; DocumentVersionId verId;
        try { docId = FinalDocId.Of(finalDocId); verId = DocumentVersionId.Of(versionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentVersionView>.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try { if (!_store.TryGet(docId, out document)) return DocumentResult<FinalDocumentVersionView>.NotFound(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentVersionView>.Unavailable(); }

        if (!_missionAuth.IsAuthorizedOnMission(actor, document.Mission))
        {
            AuditDenied(actor, document.Mission.Value, "SubmittedForSignOff");
            return DocumentResult<FinalDocumentVersionView>.Forbidden();
        }

        DocumentVersion version;
        try { version = document.SubmitForSignOff(verId, _clock.UtcNow); }
        catch (DocumentsValidationException ex)
        {
            // Version non courante / déjà soumise → conflit (message actionnable).
            return DocumentResult<FinalDocumentVersionView>.Conflict(ex.Message);
        }

        try { _store.Save(document); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentVersionView>.Unavailable(); }

        // Notifie BC-05 (port) — création d'un SignOff sur FinalDocId@version (version exacte, R-SGN-01/02).
        // L'identité serveur (US-001) et la classification héritée accompagnent la demande : l'adaptateur
        // BC-05 crée le Sign-off réel AU NOM de cet acteur, sans que BC-04 réécrive le workflow.
        _signOff.SubmitForSignOff(new SignOffSubmission(
            document.Id, version.Id, document.Mission, document.Type, version.Ordinal,
            actor.ProfileId, actor.Role.ToString(), version.Classification));

        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "VersionFrozen", document.Mission.Value, document.Id.Value, version.Id.Value,
            "Recorded", $"SubmittedForSignOff;v{version.Ordinal}"));

        return DocumentResult<FinalDocumentVersionView>.Ok(FinalDocumentViews.ToVersionView(document, version));
    }

    private void AuditDenied(AccessProfile actor, string? missionId, string action) =>
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, missionId, null, null, "Denied", "SecurityEvent:Unauthorized"));
}

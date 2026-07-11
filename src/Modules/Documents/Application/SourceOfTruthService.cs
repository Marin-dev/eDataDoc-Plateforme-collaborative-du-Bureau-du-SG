using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>
/// Service applicatif US-043 : garantir la Source of Truth unique par (mission, type[, grouping]).
/// La bascule de version faisant foi est ATOMIQUE et protégée par l'agrégat (R-FIN-01, SEC-REQ-22) : il est
/// structurellement impossible d'avoir deux versions faisant foi simultanées. Autorisation SERVEUR (P03 +
/// habilitation mission). Chaque bascule est journalisée (ancienne/nouvelle version, qui/quand).
/// </summary>
public sealed class SourceOfTruthService
{
    private readonly IFinalDocumentStore _store;
    private readonly IMissionAuthorization _missionAuth;
    private readonly ISignOffGateway _signOff;
    private readonly IDocumentsAuditSink _audit;
    private readonly IClock _clock;

    public SourceOfTruthService(
        IFinalDocumentStore store, IMissionAuthorization missionAuth, ISignOffGateway signOff,
        IDocumentsAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _missionAuth = missionAuth ?? throw new ArgumentNullException(nameof(missionAuth));
        _signOff = signOff ?? throw new ArgumentNullException(nameof(signOff));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Marque une version existante comme faisant foi (CTA « Marquer version faisant foi », US-043).</summary>
    public DocumentResult<FinalDocumentReceipt> MarkAsSourceOfTruth(AccessProfile actor, string finalDocId, string versionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!DocumentsCommandPolicy.CanMarkSourceOfTruth(actor.Role))
        {
            AuditDenied(actor, null, "FinalDocumentVersionSuperseded");
            return DocumentResult<FinalDocumentReceipt>.Forbidden();
        }

        FinalDocId docId; DocumentVersionId verId;
        try { docId = FinalDocId.Of(finalDocId); verId = DocumentVersionId.Of(versionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try { if (!_store.TryGet(docId, out document)) return DocumentResult<FinalDocumentReceipt>.NotFound(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        if (!_missionAuth.IsAuthorizedOnMission(actor, document.Mission))
        {
            AuditDenied(actor, document.Mission.Value, "FinalDocumentVersionSuperseded");
            return DocumentResult<FinalDocumentReceipt>.Forbidden();
        }

        var previousCurrent = document.CurrentSourceOfTruth;
        var invalidatedBefore = document.Versions.Where(v => v.SignOffInvalidated).Select(v => v.Id.Value)
            .ToHashSet(StringComparer.Ordinal);

        DocumentVersion version;
        try { version = document.MarkAsSourceOfTruth(verId, _clock.UtcNow); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message); }

        try { _store.Save(document); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        foreach (var v in document.Versions)
        {
            if (v.SignOffInvalidated && !invalidatedBefore.Contains(v.Id.Value))
                _signOff.InvalidateInProgress(document.Id, v.Id);
        }

        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "FinalDocumentVersionSuperseded", document.Mission.Value,
            document.Id.Value, version.Id.Value, "Recorded",
            $"NewCurrent=v{version.Ordinal};Previous={(previousCurrent is null ? "none" : "v" + previousCurrent.Ordinal)}"));

        return DocumentResult<FinalDocumentReceipt>.Ok(
            new FinalDocumentReceipt(document.Id.Value, version.Id.Value, version.Ordinal, document.Type,
                document.Grouping, version.Origin, version.IsCurrentSourceOfTruth, version.Classification));
    }

    /// <summary>
    /// Enregistre l'APPROBATION d'un Sign-off sur une version EXACTE (retour BC-05 → BC-04, R-SGN-02 / US-051).
    /// C'est la contrepartie documentaire de la décision d'approbation prise dans BC-05 : une fois la version
    /// approuvée, BC-04 marque cette version « signée » (<see cref="FinalDocument.MarkVersionSigned"/>), ce qui
    /// active le badge « Version faisant foi » (Source of Truth) au lieu de « en attente d'approbation ». Le
    /// badge reste CALCULÉ CÔTÉ SERVEUR (SEC-REQ-22) : marquer signé n'est possible que par ce chemin, jamais
    /// par le client. Idempotent (re-marquer une version déjà signée est un no-op). L'autorité du verdict
    /// d'approbation reste BC-05 ; ce service ne fait que refléter l'issue sur le référentiel documentaire.
    /// </summary>
    public DocumentResult<FinalDocumentReceipt> RecordSignOffApproval(string finalDocId, string versionId)
    {
        FinalDocId docId; DocumentVersionId verId;
        try { docId = FinalDocId.Of(finalDocId); verId = DocumentVersionId.Of(versionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try { if (!_store.TryGet(docId, out document)) return DocumentResult<FinalDocumentReceipt>.NotFound(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        DocumentVersion version;
        try
        {
            document.MarkVersionSigned(verId);
            version = document.Versions.Single(v => v.Id == verId);
        }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message); }

        try { _store.Save(document); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, "system:signoff", "FinalDocumentVersionSigned", document.Mission.Value,
            document.Id.Value, version.Id.Value, "Recorded", $"v{version.Ordinal};ApprovedSignOff"));

        return DocumentResult<FinalDocumentReceipt>.Ok(
            new FinalDocumentReceipt(document.Id.Value, version.Id.Value, version.Ordinal, document.Type,
                document.Grouping, version.Origin, version.IsCurrentSourceOfTruth, version.Classification));
    }

    private void AuditDenied(AccessProfile actor, string? missionId, string action) =>
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, missionId, null, null, "Denied", "SecurityEvent:Unauthorized"));
}

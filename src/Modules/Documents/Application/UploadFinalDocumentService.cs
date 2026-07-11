using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>Commande d'upload manuel d'un Final Document (US-042, origin = Uploaded).</summary>
public sealed record UploadFinalDocumentCommand
{
    public required string MissionId { get; init; }
    public required DocumentType DocumentType { get; init; }
    public Grouping Grouping { get; init; } = Grouping.ByType;
    public required IncomingFinalDocument File { get; init; }

    /// <summary>Confidentialité déclarée par l'utilisateur : C2 par défaut, C3 si déclaré confidentiel.</summary>
    public ConfidentialityLevel Classification { get; init; } = ConfidentialityLevel.Confidential;

    /// <summary>Department propriétaire (si contenu C3 rattaché à HR/Finance/protocole) — habilitation SEC-REQ-07.</summary>
    public string? OwnerDepartmentCode { get; init; }

    /// <summary>US-046 (DEC-0109) : lien/chemin fichier optionnel de la version uploadée. Validé puis stocké tel quel.</summary>
    public string? SourceFileLink { get; init; }
}

/// <summary>
/// Service applicatif US-042 : upload manuel d'un Final Document (<c>origin = Uploaded</c>, R-FIN-03).
/// Autorisation SERVEUR (P03 + habilitation mission) ; contrôle antimalware/conformité (type/taille) AVANT
/// tout stockage (SEC-REQ-20, AB-07) ; production d'une version faisant foi (R-FIN-01) soumise aux mêmes
/// règles de Source of Truth que les documents assemblés ; journalisation append-only.
/// </summary>
public sealed class UploadFinalDocumentService
{
    private readonly IFinalDocumentStore _store;
    private readonly IFinalDocumentScanner _scanner;
    private readonly IMissionAuthorization _missionAuth;
    private readonly ISignOffGateway _signOff;
    private readonly IDocumentIdFactory _ids;
    private readonly IDocumentsAuditSink _audit;
    private readonly IClock _clock;
    private readonly ILinkSchemePolicy _linkPolicy;

    public UploadFinalDocumentService(
        IFinalDocumentStore store, IFinalDocumentScanner scanner, IMissionAuthorization missionAuth,
        ISignOffGateway signOff, IDocumentIdFactory ids, IDocumentsAuditSink audit, IClock clock,
        ILinkSchemePolicy? linkPolicy = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _scanner = scanner ?? throw new ArgumentNullException(nameof(scanner));
        _missionAuth = missionAuth ?? throw new ArgumentNullException(nameof(missionAuth));
        _signOff = signOff ?? throw new ArgumentNullException(nameof(signOff));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        // US-046 : défaut fail-safe (https only) si le host ne fournit pas de politique (posture Production).
        _linkPolicy = linkPolicy ?? FixedLinkSchemePolicy.ProductionDefault;
    }

    public DocumentResult<FinalDocumentReceipt> Upload(AccessProfile actor, UploadFinalDocumentCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation serveur.
        if (!DocumentsCommandPolicy.CanUpload(actor.Role))
        {
            AuditDenied(actor, command.MissionId, "FinalDocumentUploaded");
            return DocumentResult<FinalDocumentReceipt>.Forbidden();
        }

        MissionRef mission;
        try { mission = MissionRef.Of(command.MissionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message); }

        if (!_missionAuth.IsAuthorizedOnMission(actor, mission))
        {
            AuditDenied(actor, command.MissionId, "FinalDocumentUploaded");
            return DocumentResult<FinalDocumentReceipt>.Forbidden();
        }

        if (command.File is null || string.IsNullOrWhiteSpace(command.File.Filename))
            return DocumentResult<FinalDocumentReceipt>.Invalid("file", "Aucun fichier fourni.");

        // 2. Contrôle antimalware / conformité AVANT stockage (SEC-REQ-20, AB-07). Rejet si l'un échoue.
        var verdict = _scanner.Scan(command.File);
        if (!verdict.Accepted)
        {
            _audit.Record(new DocumentsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "FinalDocumentUploadBlocked", mission.Value, null, null,
                "Blocked", $"Reason={verdict.Reason};File={command.File.Filename}"));
            // Message actionnable SANS jargon technique interne (type / taille).
            return DocumentResult<FinalDocumentReceipt>.Invalid(
                "file", "Fichier refusé : format non autorisé, taille dépassée ou fichier non conforme.");
        }

        // US-046 (DEC-0109) : valider le lien/chemin fichier OPTIONNEL (liste blanche ; javascript:/data:/…
        // rejeté 422). Jamais réécrit ; le MVP ne récupère pas le contenu pointé.
        var linkCheck = SourceFileLinkValidator.Validate(command.SourceFileLink, _linkPolicy);
        if (!linkCheck.Accepted)
            return DocumentResult<FinalDocumentReceipt>.Invalid("sourceFileLink", linkCheck.RejectionReason!);
        var sourceFileLink = linkCheck.Value;

        var key = new SourceOfTruthKey(mission, command.DocumentType, command.Grouping);
        var ownerDept = command.Classification == ConfidentialityLevel.HighlyConfidential
                        && !string.IsNullOrWhiteSpace(command.OwnerDepartmentCode)
            ? Department.Of(command.OwnerDepartmentCode!)
            : null;

        FinalDocument document;
        try { document = ResolveOrCreate(key); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        var invalidatedBefore = document.Versions.Where(v => v.SignOffInvalidated).Select(v => v.Id.Value)
            .ToHashSet(StringComparer.Ordinal);

        DocumentVersion version;
        try
        {
            version = document.AddUploadedVersion(
                DocumentVersionId.Of(_ids.NewVersionId()), command.File.ContentRef, command.Classification,
                ownerDept, _clock.UtcNow, sourceFileLink);
        }
        catch (DocumentsValidationException ex)
        {
            return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message);
        }

        try { _store.Save(document); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        NotifyNewInvalidations(document, invalidatedBefore);

        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "FinalDocumentUploaded", mission.Value, document.Id.Value, version.Id.Value,
            "Recorded", $"Type={command.DocumentType};File={command.File.Filename};v{version.Ordinal}"));

        // US-046 : journaliser la SAISIE du lien de version (qui/quand/quelle entité) — jamais le contenu pointé.
        if (sourceFileLink is not null)
            _audit.Record(new DocumentsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "VersionLinkSet", mission.Value, document.Id.Value, version.Id.Value,
                "Recorded", $"v{version.Ordinal}"));

        return DocumentResult<FinalDocumentReceipt>.Ok(
            new FinalDocumentReceipt(document.Id.Value, version.Id.Value, version.Ordinal, document.Type,
                document.Grouping, version.Origin, version.IsCurrentSourceOfTruth, version.Classification,
                version.SourceFileLink));
    }

    private FinalDocument ResolveOrCreate(SourceOfTruthKey key)
    {
        if (_store.TryGetByKey(key, out var existing))
            return existing;
        return FinalDocument.Create(FinalDocId.Of(_ids.NewFinalDocId()), key);
    }

    private void NotifyNewInvalidations(FinalDocument document, HashSet<string> before)
    {
        foreach (var v in document.Versions)
        {
            if (v.SignOffInvalidated && !before.Contains(v.Id.Value))
            {
                _signOff.InvalidateInProgress(document.Id, v.Id);
                _audit.Record(new DocumentsAuditEntry(
                    _clock.UtcNow, "system", "SignOffInvalidated", document.Mission.Value, document.Id.Value,
                    v.Id.Value, "Recorded", "Reason=NewVersionSupersededSubmitted"));
            }
        }
    }

    private void AuditDenied(AccessProfile actor, string? missionId, string action) =>
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, missionId, null, null, "Denied", "SecurityEvent:Unauthorized"));
}

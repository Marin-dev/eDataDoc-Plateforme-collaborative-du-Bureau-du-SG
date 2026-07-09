using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>Commande d'assemblage d'un Final Document (US-041, CTA « Generate Document »).</summary>
public sealed record AssembleDocumentCommand
{
    public required string MissionId { get; init; }
    public required DocumentType DocumentType { get; init; }
    public Grouping Grouping { get; init; } = Grouping.ByType;
    public IReadOnlyList<string> ContributionIds { get; init; } = Array.Empty<string>();

    /// <summary>US-046 (DEC-0109) : lien/chemin fichier optionnel de la version produite. Validé puis stocké tel quel.</summary>
    public string? SourceFileLink { get; init; }
}

/// <summary>
/// Service applicatif US-041 : assemble un <see cref="FinalDocument"/> à partir des Contributions retenues.
/// Autorisation SERVEUR (P03 + habilitation mission) ; revalidation R-CON-03/R-FIN-02 des Contributions
/// (aucune macro exécutée — SEC-REQ-20) ; héritage de classification ; production d'une nouvelle version
/// faisant foi candidate (supersession atomique R-FIN-01) ; propagation d'une éventuelle invalidation de
/// sign-off (R-SGN-03) ; journalisation append-only. Assemblage SIMPLE au MVP (concaténation ordonnée).
/// </summary>
public sealed class DocumentAssemblyService
{
    private readonly IFinalDocumentStore _store;
    private readonly IContributionCatalog _catalog;
    private readonly IMissionAuthorization _missionAuth;
    private readonly ISignOffGateway _signOff;
    private readonly IDocumentIdFactory _ids;
    private readonly IDocumentsAuditSink _audit;
    private readonly IClock _clock;
    private readonly ILinkSchemePolicy _linkPolicy;

    public DocumentAssemblyService(
        IFinalDocumentStore store, IContributionCatalog catalog, IMissionAuthorization missionAuth,
        ISignOffGateway signOff, IDocumentIdFactory ids, IDocumentsAuditSink audit, IClock clock,
        ILinkSchemePolicy? linkPolicy = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _missionAuth = missionAuth ?? throw new ArgumentNullException(nameof(missionAuth));
        _signOff = signOff ?? throw new ArgumentNullException(nameof(signOff));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        // US-046 : défaut fail-safe (https only) si le host ne fournit pas de politique (posture Production).
        _linkPolicy = linkPolicy ?? FixedLinkSchemePolicy.ProductionDefault;
    }

    public DocumentResult<FinalDocumentReceipt> Assemble(AccessProfile actor, AssembleDocumentCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        // 1. Autorisation serveur (rôle pivot DataDoc P03).
        if (!DocumentsCommandPolicy.CanAssemble(actor.Role))
        {
            AuditDenied(actor, command.MissionId, "DocumentAssembled");
            return DocumentResult<FinalDocumentReceipt>.Forbidden();
        }

        MissionRef mission;
        try { mission = MissionRef.Of(command.MissionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message); }

        // 2. Habilitation « sur la mission ».
        if (!_missionAuth.IsAuthorizedOnMission(actor, mission))
        {
            AuditDenied(actor, command.MissionId, "DocumentAssembled");
            return DocumentResult<FinalDocumentReceipt>.Forbidden();
        }

        // 3. Revalidation R-CON-03 / R-FIN-02 des Contributions référencées (abuse : Draft non soumis → refus).
        List<ContributionRef> refs;
        try { refs = command.ContributionIds.Select(ContributionRef.Of).ToList(); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message); }

        AssemblySupport.SelectionCheck check;
        try { check = AssemblySupport.Revalidate(_catalog, refs); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        if (!check.Ok)
        {
            _audit.Record(new DocumentsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "DocumentAssembled", command.MissionId, null, null,
                "Blocked", $"Reason={check.Reason}"));
            return DocumentResult<FinalDocumentReceipt>.Conflict(
                "Assemblage refusé : une contribution n'est pas soumise/sélectionnable (R-FIN-02 / R-CON-03).");
        }

        // US-046 (DEC-0109) : valider le lien/chemin fichier OPTIONNEL AVANT toute mutation (liste blanche
        // de schémas ; javascript:/data:/… rejeté 422). Jamais réécrit ; jamais le contenu récupéré.
        var linkCheck = SourceFileLinkValidator.Validate(command.SourceFileLink, _linkPolicy);
        if (!linkCheck.Accepted)
            return DocumentResult<FinalDocumentReceipt>.Invalid("sourceFileLink", linkCheck.RejectionReason!);
        var sourceFileLink = linkCheck.Value;

        var classification = AssemblySupport.HighestClassification(check.Descriptors);
        var ownerDept = AssemblySupport.OwnerDepartmentForC3(check.Descriptors);
        var key = new SourceOfTruthKey(mission, command.DocumentType, command.Grouping);

        // 4. Résolution de l'agrégat détenant la clé (un agrégat par clé → R-FIN-01 garanti structurellement).
        FinalDocument document;
        try { document = ResolveOrCreate(key); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        var invalidatedBefore = InvalidatedVersionIds(document);

        // 5. Ajout d'une version assemblée → devient faisant foi (supersession atomique R-FIN-01). Contenu
        //    assemblé référencé (rendu dans M365/SharePoint, pas de service externe — G0 q8).
        var contentRef = $"assembled://{key}#{_clock.UtcNow:O}";
        DocumentVersion version;
        try
        {
            version = document.AddAssembledVersion(
                DocumentVersionId.Of(_ids.NewVersionId()), refs, contentRef, classification, ownerDept, _clock.UtcNow,
                sourceFileLink);
        }
        catch (DocumentsValidationException ex)
        {
            return DocumentResult<FinalDocumentReceipt>.Invalid(ex.Field, ex.Message);
        }

        // 6. Persistance (état Erreur si indisponible → sélection conservée côté client).
        try { _store.Save(document); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentReceipt>.Unavailable(); }

        // 7. Propagation de l'invalidation d'un sign-off en cours (R-SGN-03) vers BC-05 (port).
        NotifyNewInvalidations(document, invalidatedBefore);

        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "DocumentAssembled", mission.Value, document.Id.Value, version.Id.Value,
            "Recorded", $"Type={command.DocumentType};Grouping={command.Grouping};Sources={refs.Count};v{version.Ordinal}"));

        // US-046 : journaliser la SAISIE du lien de version (qui/quand/quelle entité) — jamais le contenu pointé.
        if (sourceFileLink is not null)
            _audit.Record(new DocumentsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "VersionLinkSet", mission.Value, document.Id.Value, version.Id.Value,
                "Recorded", $"v{version.Ordinal}"));

        return DocumentResult<FinalDocumentReceipt>.Ok(ToReceipt(document, version));
    }

    /// <summary>
    /// Retouche le contenu d'une version NON figée (avant soumission). Refuse une version figée (R-FIN-04,
    /// SEC-REQ-21) : le domaine rejette l'édition ; une nouvelle version devra être assemblée (garde US-044).
    /// </summary>
    public DocumentResult EditVersion(AccessProfile actor, string finalDocId, string versionId, string newContentRef)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!DocumentsCommandPolicy.CanAssemble(actor.Role))
            return DocumentResult.Forbidden();

        FinalDocId docId; DocumentVersionId verId;
        try { docId = FinalDocId.Of(finalDocId); verId = DocumentVersionId.Of(versionId); }
        catch (DocumentsValidationException ex) { return DocumentResult.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try { if (!_store.TryGet(docId, out document)) return DocumentResult.NotFound(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult.Unavailable(); }

        try { document.EditVersionContent(verId, newContentRef); }
        catch (DocumentsValidationException ex)
        {
            // Version figée → conflit (édition interdite, création d'une nouvelle version requise).
            return ex.Field == "frozen"
                ? DocumentResult.Conflict(ex.Message)
                : DocumentResult.Invalid(ex.Field, ex.Message);
        }

        try { _store.Save(document); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult.Unavailable(); }

        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "VersionEdited", document.Mission.Value, document.Id.Value, verId.Value,
            "Recorded", null));
        return DocumentResult.Ok();
    }

    private FinalDocument ResolveOrCreate(SourceOfTruthKey key)
    {
        if (_store.TryGetByKey(key, out var existing))
            return existing;
        return FinalDocument.Create(FinalDocId.Of(_ids.NewFinalDocId()), key);
    }

    private static HashSet<string> InvalidatedVersionIds(FinalDocument document) =>
        document.Versions.Where(v => v.SignOffInvalidated).Select(v => v.Id.Value).ToHashSet(StringComparer.Ordinal);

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

    private static FinalDocumentReceipt ToReceipt(FinalDocument document, DocumentVersion version) =>
        new(document.Id.Value, version.Id.Value, version.Ordinal, document.Type, document.Grouping,
            version.Origin, version.IsCurrentSourceOfTruth, version.Classification, version.SourceFileLink);

    private void AuditDenied(AccessProfile actor, string? missionId, string action) =>
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, action, missionId, null, null, "Denied", "SecurityEvent:Unauthorized"));
}

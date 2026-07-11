using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.Documents.Infrastructure;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>Projection des <see cref="DocumentVersion"/> en vues (badge calculé serveur — SEC-REQ-22).</summary>
public static class FinalDocumentViews
{
    public static FinalDocumentVersionView ToVersionView(FinalDocument document, DocumentVersion version) =>
        new(document.Id.Value, version.Id.Value, version.Ordinal, document.Mission.Value, document.Type,
            document.Grouping, version.Origin, version.Classification, version.IsCurrentSourceOfTruth,
            version.IsFrozen, version.IsSigned, SourceOfTruthBadge.For(version), version.SourceContributions.Count,
            version.SourceFileLink);
}

/// <summary>
/// Service applicatif US-061 (et lecture US-043) : identifier sans ambiguïté la version faisant foi.
/// La détermination de l'autorité est CALCULÉE CÔTÉ SERVEUR (le client ne recompute jamais — SEC-REQ-22) :
/// une version supersédée ou non signée n'est jamais présentée comme finale. Lecture soumise à la garde
/// (capacité <c>ReadDocument</c> + habilitation mission + C3) ; refus NEUTRE sans révéler l'existence.
/// L'ouverture d'une version non courante est journalisée (abuse : lien direct vers une version supersédée).
/// </summary>
public sealed class FinalDocumentConsultationReader
{
    private readonly IFinalDocumentStore _store;
    private readonly DocumentReadPolicy _readPolicy;
    private readonly IMissionAuthorization _missionAuth;
    private readonly IDocumentsAuditSink _audit;
    private readonly IClock _clock;

    public FinalDocumentConsultationReader(
        IFinalDocumentStore store, DocumentReadPolicy readPolicy, IMissionAuthorization missionAuth,
        IDocumentsAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _readPolicy = readPolicy ?? throw new ArgumentNullException(nameof(readPolicy));
        _missionAuth = missionAuth ?? throw new ArgumentNullException(nameof(missionAuth));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Ouvre une version précise (US-061). Une version non courante est renvoyée clairement marquée
    /// « non courante » (badge <see cref="SourceOfTruthBadgeState.Superseded"/>), son ouverture est
    /// journalisée, et aucun badge « Version faisant foi » n'y apparaît (abuse : lien direct).
    /// </summary>
    public DocumentResult<FinalDocumentVersionView> OpenVersion(AccessProfile actor, string finalDocId, string versionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        FinalDocId docId; DocumentVersionId verId;
        try { docId = FinalDocId.Of(finalDocId); verId = DocumentVersionId.Of(versionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentVersionView>.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try { if (!_store.TryGet(docId, out document)) return DocumentResult<FinalDocumentVersionView>.NotFound(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentVersionView>.Unavailable(); }

        // Garde de lecture : capacité + habilitation mission + C3. Refus NEUTRE (NotFound) sans révéler l'existence.
        if (!Authorized(actor, document))
        {
            AuditDenied(actor, document);
            return DocumentResult<FinalDocumentVersionView>.NotFound();
        }

        var version = document.Versions.SingleOrDefault(v => v.Id == verId);
        if (version is null)
            return DocumentResult<FinalDocumentVersionView>.NotFound();

        // Journalisation de l'ouverture d'une version NON courante (US-061 abuse / auditabilité).
        if (!version.IsCurrentSourceOfTruth)
        {
            _audit.Record(new DocumentsAuditEntry(
                _clock.UtcNow, actor.ProfileId, "NonCurrentVersionOpened", document.Mission.Value,
                document.Id.Value, version.Id.Value, "Recorded", $"v{version.Ordinal}"));
        }

        return DocumentResult<FinalDocumentVersionView>.Ok(FinalDocumentViews.ToVersionView(document, version));
    }

    /// <summary>
    /// ADR-039 : descripteur de CONTENU d'une version précise (identité + classification + Contributions
    /// sources dans l'ordre d'assemblage), pour que le host compose le TEXTE RÉEL du document assemblé et le
    /// serve en flux (rendu in-app). Réutilise EXACTEMENT la même garde de lecture que
    /// <see cref="OpenVersion"/> (capacité <c>ReadDocument</c> + habilitation mission + C3) : refus NEUTRE
    /// (<see cref="FailureKind.NotFound"/>) hors portée, tentative journalisée. Aucun contenu ici (identités
    /// seules) — le texte est composé par le host, APRÈS que cette garde a autorisé la lecture.
    /// </summary>
    public DocumentResult<AssembledContentDescriptor> GetAssembledContent(
        AccessProfile actor, string missionId, string finalDocId, string versionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionRef mission; FinalDocId docId; DocumentVersionId verId;
        try
        {
            mission = MissionRef.Of(missionId);
            docId = FinalDocId.Of(finalDocId);
            verId = DocumentVersionId.Of(versionId);
        }
        catch (DocumentsValidationException ex) { return DocumentResult<AssembledContentDescriptor>.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try { if (!_store.TryGet(docId, out document)) return DocumentResult<AssembledContentDescriptor>.NotFound(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<AssembledContentDescriptor>.Unavailable(); }

        // Cohérence de route : le document doit relever de la mission demandée. Décalage = MÊME 404 neutre
        // qu'une ressource absente (aucun oracle d'existence — non-divulgation).
        if (document.Mission != mission)
            return DocumentResult<AssembledContentDescriptor>.NotFound();

        // Garde de lecture SERVEUR (capacité ReadDocument + habilitation mission + C3). Refus NEUTRE, journalisé.
        if (!Authorized(actor, document))
        {
            AuditDenied(actor, document);
            return DocumentResult<AssembledContentDescriptor>.NotFound();
        }

        var version = document.Versions.SingleOrDefault(v => v.Id == verId);
        if (version is null)
            return DocumentResult<AssembledContentDescriptor>.NotFound();

        // Journalisation de la consultation du contenu (qui/quand/version) — jamais le contenu lui-même.
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "AssembledContentOpened", document.Mission.Value, document.Id.Value,
            version.Id.Value, "Recorded", $"v{version.Ordinal};Sources={version.SourceContributions.Count}"));

        return DocumentResult<AssembledContentDescriptor>.Ok(new AssembledContentDescriptor(
            document.Id.Value, version.Id.Value, version.Ordinal, document.Mission.Value,
            version.Classification, version.SourceContributions.Select(s => s.Value).ToList()));
    }

    /// <summary>
    /// Renvoie la version faisant foi courante d'un Final Document (US-043 workspace / US-061 mobile). Si
    /// aucune version faisant foi n'existe → état Vide (<see cref="FailureKind.NotFound"/> métier neutre côté
    /// lecture : « aucun document faisant foi »), distinct d'un refus d'accès.
    /// </summary>
    public DocumentResult<FinalDocumentVersionView> GetCurrentForKey(
        AccessProfile actor, string missionId, DocumentType type, Grouping grouping)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<FinalDocumentVersionView>.Invalid(ex.Field, ex.Message); }

        FinalDocument document;
        try
        {
            if (!_store.TryGetByKey(new SourceOfTruthKey(mission, type, grouping), out document))
                return DocumentResult<FinalDocumentVersionView>.NotFound(); // état Vide : aucun document pour la clé
        }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<FinalDocumentVersionView>.Unavailable(); }

        if (!Authorized(actor, document))
        {
            AuditDenied(actor, document);
            return DocumentResult<FinalDocumentVersionView>.NotFound();
        }

        var current = document.CurrentSourceOfTruth;
        if (current is null)
            return DocumentResult<FinalDocumentVersionView>.NotFound(); // état Vide : pas de version faisant foi

        return DocumentResult<FinalDocumentVersionView>.Ok(FinalDocumentViews.ToVersionView(document, current));
    }

    /// <summary>Vues des versions faisant foi de tous les Final Documents d'une mission (workspace — cohérence du badge).</summary>
    public DocumentResult<IReadOnlyList<FinalDocumentVersionView>> ListCurrentForMission(AccessProfile actor, string missionId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        MissionRef mission;
        try { mission = MissionRef.Of(missionId); }
        catch (DocumentsValidationException ex) { return DocumentResult<IReadOnlyList<FinalDocumentVersionView>>.Invalid(ex.Field, ex.Message); }

        IReadOnlyList<FinalDocument> all;
        try { all = _store.All(); }
        catch (DocumentsStoreUnavailableException) { return DocumentResult<IReadOnlyList<FinalDocumentVersionView>>.Unavailable(); }

        var views = new List<FinalDocumentVersionView>();
        foreach (var document in all.Where(d => d.Mission == mission))
        {
            if (!Authorized(actor, document)) continue; // hors périmètre : non listé (pas de fuite)
            var current = document.CurrentSourceOfTruth;
            if (current is not null)
                views.Add(FinalDocumentViews.ToVersionView(document, current));
        }
        return DocumentResult<IReadOnlyList<FinalDocumentVersionView>>.Ok(views);
    }

    private bool Authorized(AccessProfile actor, FinalDocument document) =>
        _missionAuth.IsAuthorizedOnMission(actor, document.Mission)
        && _readPolicy.CanRead(actor, document.Classification, document.OwnerDepartment);

    private void AuditDenied(AccessProfile actor, FinalDocument document) =>
        _audit.Record(new DocumentsAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ReadDocument", document.Mission.Value, document.Id.Value, null,
            "Denied", "SecurityEvent:Unauthorized"));
}

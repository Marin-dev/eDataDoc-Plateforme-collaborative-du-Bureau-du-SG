using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Documents.Domain;

/// <summary>
/// Aggregate Root <c>FinalDocument</c> (domain-model.md §BC-04). Un agrégat = une <see cref="SourceOfTruthKey"/>
/// (Mission, DocumentType[, Grouping]) ; il détient toutes ses <see cref="DocumentVersion"/> et protège :
///
/// - <b>R-FIN-01</b> : au plus UNE version <see cref="DocumentVersion.IsCurrentSourceOfTruth"/> à tout instant ;
///   assembler/uploader/marquer une nouvelle version supersède la précédente (conservée, non courante).
/// - <b>R-FIN-02</b> : une version <see cref="DocumentOrigin.Assembled"/> référence ses Contributions sources
///   (la conformité R-CON-03 est revérifiée par la couche application via le catalogue BC-03).
/// - <b>R-FIN-03</b> : une version peut être <see cref="DocumentOrigin.Uploaded"/> (upload manuel autorisé).
/// - <b>R-FIN-04</b> : la version soumise au sign-off est figée ; toute édition crée une nouvelle version,
///   ce qui invalide le sign-off en cours (R-SGN-03).
///
/// L'unicité de la Source of Truth est garantie STRUCTURELLEMENT (un agrégat par clé + bascule atomique
/// interne), pas seulement par une contrainte de base ni par l'UI.
/// </summary>
public sealed class FinalDocument
{
    private readonly List<DocumentVersion> _versions = new();

    public FinalDocId Id { get; }
    public SourceOfTruthKey Key { get; }
    public MissionRef Mission => Key.Mission;
    public DocumentType Type => Key.Type;
    public Grouping Grouping => Key.Grouping;

    /// <summary>
    /// Department propriétaire retenue pour l'habilitation C3 (la plus restrictive des Contributions
    /// sources), ou null si le document n'est pas rattaché à une Department confidentielle (SEC-REQ-07).
    /// </summary>
    public Department? OwnerDepartment { get; private set; }

    public IReadOnlyList<DocumentVersion> Versions => _versions;

    /// <summary>Classification courante de l'agrégat = la plus élevée de ses versions (héritage, R-FIN-01/US-043).</summary>
    public ConfidentialityLevel Classification =>
        _versions.Count == 0 ? ConfidentialityLevel.PublicInternal : _versions.Max(v => v.Classification);

    /// <summary>Version faisant foi courante (R-FIN-01) — au plus une, ou null si aucune (état Vide).</summary>
    public DocumentVersion? CurrentSourceOfTruth =>
        _versions.SingleOrDefault(v => v.IsCurrentSourceOfTruth);

    private FinalDocument(FinalDocId id, SourceOfTruthKey key, Department? ownerDepartment)
    {
        Id = id;
        Key = key;
        OwnerDepartment = ownerDepartment;
    }

    /// <summary>Crée un FinalDocument vide pour une clé (aucune version encore : état Vide).</summary>
    public static FinalDocument Create(FinalDocId id, SourceOfTruthKey key)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(key);
        return new FinalDocument(id, key, ownerDepartment: null);
    }

    /// <summary>Reconstruit un agrégat depuis un état persisté (clone / historique).</summary>
    public static FinalDocument Rehydrate(
        FinalDocId id, SourceOfTruthKey key, Department? ownerDepartment, IEnumerable<DocumentVersion> versions)
    {
        var doc = new FinalDocument(id, key, ownerDepartment);
        doc._versions.AddRange(versions ?? Enumerable.Empty<DocumentVersion>());
        return doc;
    }

    private int NextOrdinal() => _versions.Count == 0 ? 1 : _versions.Max(v => v.Ordinal) + 1;

    /// <summary>
    /// Ajoute une version ASSEMBLÉE (US-041, R-FIN-02) et la rend faisant foi (supersession atomique de
    /// la précédente — R-FIN-01). Si la version précédente était figée/soumise, son sign-off est invalidé
    /// (R-SGN-03). Non signée : le badge indiquera « en attente d'approbation » (US-043).
    /// </summary>
    public DocumentVersion AddAssembledVersion(
        DocumentVersionId versionId, IReadOnlyList<ContributionRef> sources, string contentRef,
        ConfidentialityLevel classification, Department? ownerDepartment, DateTimeOffset now,
        string? sourceFileLink = null)
    {
        ArgumentNullException.ThrowIfNull(versionId);
        if (sources is null || sources.Count == 0)
            throw new DocumentsValidationException("contribution",
                "Un document assemblé référence au moins une Contribution source (R-FIN-02).");
        if (string.IsNullOrWhiteSpace(contentRef))
            throw new DocumentsValidationException("content", "La référence de contenu assemblé est requise.");

        var version = DocumentVersion.New(
            versionId, NextOrdinal(), DocumentOrigin.Assembled, sources, contentRef, classification, now,
            sourceFileLink);
        _versions.Add(version);
        PromoteToSourceOfTruth(version);
        MergeOwnerDepartment(ownerDepartment, classification);
        return version;
    }

    /// <summary>
    /// Ajoute une version UPLOADÉE manuellement (US-042, R-FIN-03) et la rend faisant foi (R-FIN-01).
    /// Le fichier a déjà été contrôlé (antimalware/conformité) par la couche application AVANT stockage.
    /// </summary>
    public DocumentVersion AddUploadedVersion(
        DocumentVersionId versionId, string contentRef, ConfidentialityLevel classification,
        Department? ownerDepartment, DateTimeOffset now, string? sourceFileLink = null)
    {
        ArgumentNullException.ThrowIfNull(versionId);
        if (string.IsNullOrWhiteSpace(contentRef))
            throw new DocumentsValidationException("content", "La référence du fichier uploadé est requise.");

        var version = DocumentVersion.New(
            versionId, NextOrdinal(), DocumentOrigin.Uploaded, Array.Empty<ContributionRef>(),
            contentRef, classification, now, sourceFileLink);
        _versions.Add(version);
        PromoteToSourceOfTruth(version);
        MergeOwnerDepartment(ownerDepartment, classification);
        return version;
    }

    /// <summary>
    /// Marque une version existante comme faisant foi (US-043, CTA « Marquer version faisant foi »).
    /// Bascule ATOMIQUE : l'ancienne courante repasse non-courante ; il est IMPOSSIBLE d'avoir deux versions
    /// faisant foi simultanées (R-FIN-01, SEC-REQ-22).
    /// </summary>
    public DocumentVersion MarkAsSourceOfTruth(DocumentVersionId versionId, DateTimeOffset now)
    {
        var version = Require(versionId);
        PromoteToSourceOfTruth(version);
        return version;
    }

    /// <summary>
    /// Fige la version courante à la soumission au sign-off (US-044, R-FIN-04). La version doit être la
    /// version faisant foi courante et non déjà soumise. Émet le fait « figée » ; l'appel à BC-05 est
    /// réalisé par la couche application via le port <c>ISignOffGateway</c>.
    /// </summary>
    public DocumentVersion SubmitForSignOff(DocumentVersionId versionId, DateTimeOffset now)
    {
        var version = Require(versionId);
        if (!version.IsCurrentSourceOfTruth)
            throw new DocumentsValidationException("SourceOfTruth",
                "Seule la version faisant foi courante peut être soumise au sign-off.");
        if (version.SubmittedForSignOff)
            throw new DocumentsValidationException("signoff", "Cette version est déjà soumise au sign-off.");
        version.Freeze(now);
        return version;
    }

    /// <summary>
    /// Édite en place le contenu d'une version NON figée (retouche avant soumission). Refuse une version
    /// figée (R-FIN-04) : l'appelant devra passer par <see cref="AddAssembledVersion"/>/<see cref="AddUploadedVersion"/>.
    /// </summary>
    public void EditVersionContent(DocumentVersionId versionId, string newContentRef) =>
        Require(versionId).EditContent(newContentRef);

    /// <summary>Enregistre l'approbation du sign-off sur une version exacte (retour BC-05, R-SGN-02). Active le badge « faisant foi ».</summary>
    public void MarkVersionSigned(DocumentVersionId versionId) => Require(versionId).MarkSigned();

    private DocumentVersion Require(DocumentVersionId versionId)
    {
        ArgumentNullException.ThrowIfNull(versionId);
        var version = _versions.SingleOrDefault(v => v.Id == versionId)
            ?? throw new DocumentsValidationException("DocumentVersionId", "Version introuvable dans ce document.");
        return version;
    }

    // Bascule atomique de la Source of Truth : au plus une courante (R-FIN-01) ; invalide le sign-off de
    // l'ancienne courante si elle était soumise (R-SGN-03).
    private void PromoteToSourceOfTruth(DocumentVersion version)
    {
        foreach (var other in _versions)
        {
            if (ReferenceEquals(other, version)) continue;
            if (other.IsCurrentSourceOfTruth)
            {
                other.ClearCurrent();
                if (other.SubmittedForSignOff && !other.IsSigned)
                    other.InvalidateSignOff();
            }
        }
        version.MarkCurrent();

        if (CurrentSourceOfTruth is null || _versions.Count(v => v.IsCurrentSourceOfTruth) != 1)
            throw new DocumentsValidationException("SourceOfTruth",
                "Invariant R-FIN-01 violé : il doit exister exactement une version faisant foi.");
    }

    private void MergeOwnerDepartment(Department? ownerDepartment, ConfidentialityLevel classification)
    {
        // La Department propriétaire n'est retenue que pour un contenu confidentiel (C3) — support de
        // l'habilitation SEC-REQ-07. Un contenu C3 sans Department se rattache au périmètre "_global".
        if (classification == ConfidentialityLevel.HighlyConfidential && ownerDepartment is not null)
            OwnerDepartment = ownerDepartment;
    }
}

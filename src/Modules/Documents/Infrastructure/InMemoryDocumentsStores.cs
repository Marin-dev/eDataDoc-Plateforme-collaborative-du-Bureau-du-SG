using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Infrastructure;

/// <summary>Levée quand le référentiel BC-04 est indisponible (simule l'état Erreur — US-040..044/US-061).</summary>
public sealed class DocumentsStoreUnavailableException : Exception
{
    public DocumentsStoreUnavailableException() : base("Référentiel des documents finaux indisponible.") { }
}

/// <summary>
/// Adaptateur en mémoire du référentiel <see cref="FinalDocument"/> (MVP / support de test).
///
/// Sémantique COPY-ON-READ : <see cref="TryGet"/>/<see cref="TryGetByKey"/>/<see cref="All"/> renvoient des
/// CLONES de l'état committé ; <see cref="Save"/> remplace le snapshot committé. Un agrégat par
/// <see cref="SourceOfTruthKey"/> (garantit R-FIN-01). Aucune API de suppression physique (historique conservé).
/// L'adaptateur EF Core (schéma <c>documents</c>) le remplacera sans toucher au domaine.
/// </summary>
public sealed class InMemoryFinalDocumentStore : IFinalDocumentStore
{
    private readonly Dictionary<string, FinalDocument> _committed = new(StringComparer.Ordinal);

    /// <summary>Interrupteur de test : force l'indisponibilité à l'ÉCRITURE.</summary>
    public bool SimulateUnavailable { get; set; }

    /// <summary>Interrupteur de test : force l'indisponibilité à la LECTURE.</summary>
    public bool SimulateReadUnavailable { get; set; }

    public void Save(FinalDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (SimulateUnavailable)
            throw new DocumentsStoreUnavailableException();
        _committed[document.Id.Value] = Clone(document);
    }

    public bool TryGet(FinalDocId id, out FinalDocument document)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (SimulateReadUnavailable)
            throw new DocumentsStoreUnavailableException();
        if (_committed.TryGetValue(id.Value, out var committed))
        {
            document = Clone(committed);
            return true;
        }
        document = null!;
        return false;
    }

    public bool TryGetByKey(SourceOfTruthKey key, out FinalDocument document)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (SimulateReadUnavailable)
            throw new DocumentsStoreUnavailableException();
        var match = _committed.Values.FirstOrDefault(d => d.Key == key);
        if (match is not null)
        {
            document = Clone(match);
            return true;
        }
        document = null!;
        return false;
    }

    public IReadOnlyList<FinalDocument> All()
    {
        if (SimulateReadUnavailable)
            throw new DocumentsStoreUnavailableException();
        return _committed.Values.Select(Clone).ToList();
    }

    /// <summary>Nombre de documents committés (support de test).</summary>
    public int Count => _committed.Count;

    private static FinalDocument Clone(FinalDocument source) =>
        FinalDocument.Rehydrate(
            source.Id, source.Key, source.OwnerDepartment,
            source.Versions.Select(v => DocumentVersion.Rehydrate(
                v.Id, v.Ordinal, v.Origin, v.SourceContributions, v.ContentRef, v.Classification, v.CreatedAtUtc,
                v.IsCurrentSourceOfTruth, v.IsFrozen, v.SubmittedForSignOff, v.IsSigned, v.SignOffInvalidated,
                v.FrozenAtUtc,
                // US-046 : préserver le lien/chemin fichier de la version à travers la copie (copy-on-read).
                v.SourceFileLink)));
}

/// <summary>Fournisseur d'identités déterministe (préfixe + compteur) — reproductible pour les tests.</summary>
public sealed class SequentialDocumentIdFactory : IDocumentIdFactory
{
    private int _docCounter;
    private int _versionCounter;

    public string NewFinalDocId() => $"FDOC-{++_docCounter:D4}";
    public string NewVersionId() => $"FVER-{++_versionCounter:D4}";
}

/// <summary>
/// Scanner « propre par défaut » pour le MVP / support de test (SEC-REQ-20). Contrôle de CONFORMITÉ minimal
/// (extension .docx/.pdf autorisée, taille bornée) mais NE remplace PAS l'analyse antimalware réelle,
/// fournie par l'adaptateur d'intégration (@devops / @security). Aucune macro exécutée.
/// </summary>
public sealed class ConformanceFinalDocumentScanner : IFinalDocumentScanner
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".docx", ".doc", ".pdf"
    };

    private readonly long _maxSizeBytes;

    public ConformanceFinalDocumentScanner(long maxSizeBytes = 50L * 1024 * 1024) => _maxSizeBytes = maxSizeBytes;

    public FileScanResult Scan(IncomingFinalDocument file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var ext = System.IO.Path.GetExtension(file.Filename);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            return FileScanResult.Rejected($"Extension non autorisée: {ext}");
        if (file.SizeBytes <= 0 || file.SizeBytes > _maxSizeBytes)
            return FileScanResult.Rejected("Taille de fichier hors limite.");
        return FileScanResult.Clean();
    }
}

/// <summary>
/// Adaptateur MVP d'autorisation « sur la mission » (port BC-02). Au MVP simulé, aucun binding profil ↔
/// mission n'existe : ce double applique une doctrine <b>fail-closed (refus par défaut)</b> — toute mission
/// est REFUSÉE tant qu'elle n'a pas été explicitement habilitée via <see cref="Allow"/> (allow-list).
///
/// Correction de sécurité R-G5-06 / DEC-0079 : l'ancienne posture « liste de refus » était fail-open (elle
/// laissait passer en cas de doute) ; elle est remplacée par une allow-list explicite. En l'absence
/// d'habilitation, l'accès est refusé, alignant ce double sur le comportement attendu de l'adaptateur réel
/// (ACL mission BC-02, source de vérité SEC-REQ-32) fourni à l'intégration.
/// </summary>
public sealed class ConfigurableMissionAuthorization : IMissionAuthorization
{
    private readonly HashSet<string> _allowed = new(StringComparer.Ordinal);

    /// <summary>Habilite explicitement une mission (allow-list). Sans appel, la mission reste refusée (fail-closed).</summary>
    public ConfigurableMissionAuthorization Allow(string missionId) { _allowed.Add(missionId); return this; }

    public bool IsAuthorizedOnMission(AccessProfile profile, MissionRef mission)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(mission);
        return _allowed.Contains(mission.Value); // refus par défaut : autorisé UNIQUEMENT si explicitement habilité
    }
}

/// <summary>
/// Adaptateur no-op du port BC-05 pour le MVP / support de test : enregistre les soumissions/invalidations
/// sans réécrire le workflow d'approbation (contrat possédé par la lane BC-05). L'adaptateur réel est fourni
/// à l'intégration (US-044 [int. BC-05]).
/// </summary>
public sealed class RecordingSignOffGateway : ISignOffGateway
{
    public List<SignOffSubmission> Submissions { get; } = new();
    public List<(FinalDocId Doc, DocumentVersionId Version)> Invalidations { get; } = new();

    public void SubmitForSignOff(SignOffSubmission submission) => Submissions.Add(submission);
    public void InvalidateInProgress(FinalDocId finalDocId, DocumentVersionId versionId) =>
        Invalidations.Add((finalDocId, versionId));
}

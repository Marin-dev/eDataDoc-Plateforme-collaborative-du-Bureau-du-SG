namespace EDataDoc.Modules.Mission.Domain;

/// <summary>
/// Entité <c>MissionPackage</c> de l'agrégat <see cref="MissionWorkspace"/> (US-060, domain-model.md §BC-02).
///
/// Regroupe les Final Documents (référencés par identité — BC-04) mis à disposition du SG. Invariant
/// R-MIS-04 : à tout instant, UN SEUL Mission Package est marqué source de vérité. Au MVP, une mission
/// porte au plus un package courant. Le contenu des documents n'est jamais copié ici (résidence M365,
/// G0 q8) : seules les références et le marqueur « faisant foi » vivent dans l'agrégat.
/// </summary>
public sealed class MissionPackage
{
    private readonly List<FinalDocumentRef> _finalDocuments;

    public PackageId Id { get; }
    public IReadOnlyList<FinalDocumentRef> FinalDocuments => _finalDocuments;

    /// <summary>R-MIS-04 / R-FIN-01 : ce package est-il la version faisant foi (source of truth) ?</summary>
    public bool IsCurrentSourceOfTruth { get; }

    private MissionPackage(PackageId id, IEnumerable<FinalDocumentRef> finalDocuments, bool isCurrentSourceOfTruth)
    {
        Id = id;
        _finalDocuments = finalDocuments.ToList();
        IsCurrentSourceOfTruth = isCurrentSourceOfTruth;
    }

    public static MissionPackage Create(PackageId id, IEnumerable<FinalDocumentRef> finalDocuments)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(finalDocuments);
        return new MissionPackage(id, finalDocuments, isCurrentSourceOfTruth: true);
    }

    public static MissionPackage Rehydrate(PackageId id, IEnumerable<FinalDocumentRef> finalDocuments, bool isCurrentSourceOfTruth)
        => new(id, finalDocuments ?? Enumerable.Empty<FinalDocumentRef>(), isCurrentSourceOfTruth);

    public bool Contains(FinalDocumentRef docRef) => _finalDocuments.Contains(docRef);
}

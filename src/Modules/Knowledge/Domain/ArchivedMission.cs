using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Knowledge.Domain;

/// <summary>
/// Aggregate Root <c>ArchivedMission</c> (domain-model.md §BC-06, US-073).
///
/// Archive PRÉSERVANTE d'une mission, devenant la <c>source of record</c>. Protège ses invariants :
///   - R-ARC-01 : ne peut être créée que si la mission est <c>Executed</c> ET qu'un Mission Report existe
///     (précondition vérifiée EN AMONT par le service via les ports BC-02/BC-06).
///   - R-ARC-02 : IMMUABLE après archivage — aucun mutateur n'est exposé ; l'état est figé à la construction.
///
/// La classification des matériaux archivés est PRÉSERVÉE (C0..C3) ; la rétention appliquée est de 10 ans
/// (DEC-0022). Le lien calendaire de la mission pointe désormais vers l'archive (R-MIS-03 côté BC-02).
/// </summary>
public sealed class ArchivedMission
{
    /// <summary>Rétention réglementaire des archives de mission (DEC-0022) : 10 ans.</summary>
    public const int RetentionYears = 10;

    private readonly List<FinalDocumentRef> _finalDocuments;

    public ArchiveId Id { get; }
    public MissionRef Mission { get; }

    /// <summary>Classification préservée des matériaux archivés (R-ARC-02).</summary>
    public ConfidentialityLevel Confidentiality { get; }

    public IReadOnlyList<FinalDocumentRef> FinalDocuments => _finalDocuments;
    public string ArchivedBy { get; }
    public DateTimeOffset ArchivedAt { get; }

    /// <summary>Le lien calendaire de la mission a-t-il été redirigé vers l'archive (R-MIS-03) ?</summary>
    public bool CalendarLinkRedirected { get; }

    private ArchivedMission(
        ArchiveId id, MissionRef mission, ConfidentialityLevel confidentiality,
        IEnumerable<FinalDocumentRef> finalDocuments, string archivedBy, DateTimeOffset archivedAt,
        bool calendarLinkRedirected)
    {
        Id = id;
        Mission = mission;
        Confidentiality = confidentiality;
        _finalDocuments = finalDocuments.ToList();
        ArchivedBy = archivedBy;
        ArchivedAt = archivedAt;
        CalendarLinkRedirected = calendarLinkRedirected;
    }

    /// <summary>
    /// Crée l'archive préservante (US-073). Les préconditions R-ARC-01 (mission Executed + report existant)
    /// sont vérifiées EN AMONT par le service. L'archive naît immuable, classification préservée, lien
    /// calendaire redirigé.
    /// </summary>
    public static ArchivedMission Create(
        ArchiveId id, MissionRef mission, ConfidentialityLevel confidentiality,
        IEnumerable<FinalDocumentRef> finalDocuments, string archivedBy, DateTimeOffset archivedAt)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(mission);
        if (string.IsNullOrWhiteSpace(archivedBy))
            throw new KnowledgeValidationException("archivedBy", "L'acteur de l'archivage est requis.");

        return new ArchivedMission(
            id, mission, confidentiality, finalDocuments ?? Enumerable.Empty<FinalDocumentRef>(),
            archivedBy.Trim(), archivedAt, calendarLinkRedirected: true);
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static ArchivedMission Rehydrate(
        ArchiveId id, MissionRef mission, ConfidentialityLevel confidentiality,
        IEnumerable<FinalDocumentRef> finalDocuments, string archivedBy, DateTimeOffset archivedAt,
        bool calendarLinkRedirected)
        => new(id, mission, confidentiality, finalDocuments, archivedBy, archivedAt, calendarLinkRedirected);
}

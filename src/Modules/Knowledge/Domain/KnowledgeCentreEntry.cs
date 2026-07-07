using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Knowledge.Domain;

/// <summary>
/// Read model <c>KnowledgeCentreEntry</c> (domain-model.md §BC-06, US-081/082).
///
/// Élément curé exposé pour la réutilisation inter-missions : Mission Report publiés, références, templates,
/// guidelines, key corporate documents. Porte la classification et l'éventuel cloisonnement Department
/// nécessaires au filtrage par droits (R-SRC-02, refus par défaut).
///
/// Invariant clé (US-081) : une entrée de catégorie <see cref="KnowledgeCategory.MissionReport"/> N'EXISTE
/// dans le read model exposé QUE si le report sous-jacent est <c>Published</c> (R-REP-02). Le filtre est
/// appliqué par le reader (jamais post-filtrage client), en consultant l'état de publication réel.
/// </summary>
public sealed class KnowledgeCentreEntry
{
    public EntryId Id { get; }
    public KnowledgeCategory Category { get; }
    public string Title { get; }

    /// <summary>Cloisonnement optionnel par Department (null = contenu transverse). Sert le filtre R-SRC-02.</summary>
    public Department? Department { get; }

    public ConfidentialityLevel Confidentiality { get; }

    /// <summary>Report sous-jacent pour la catégorie <see cref="KnowledgeCategory.MissionReport"/> (visibilité conditionnée à Published).</summary>
    public ReportId? SourceReport { get; }

    /// <summary>Mission d'origine (traçabilité), si applicable.</summary>
    public MissionRef? SourceMission { get; }

    /// <summary>Compteur de réutilisation (KPI K8, US-082) — incrémenté uniquement sur réutilisation autorisée aboutie.</summary>
    public int ReuseCount { get; private set; }

    private KnowledgeCentreEntry(
        EntryId id, KnowledgeCategory category, string title, Department? department,
        ConfidentialityLevel confidentiality, ReportId? sourceReport, MissionRef? sourceMission, int reuseCount)
    {
        Id = id;
        Category = category;
        Title = title;
        Department = department;
        Confidentiality = confidentiality;
        SourceReport = sourceReport;
        SourceMission = sourceMission;
        ReuseCount = reuseCount;
    }

    /// <summary>Crée une entrée curée du Knowledge Centre.</summary>
    public static KnowledgeCentreEntry Create(
        EntryId id, KnowledgeCategory category, string? title, Department? department,
        ConfidentialityLevel confidentiality, ReportId? sourceReport = null, MissionRef? sourceMission = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        var cleanTitle = KnowledgeText.SanitizeRequired(title, "title");
        if (category == KnowledgeCategory.MissionReport && sourceReport is null)
            throw new KnowledgeValidationException("sourceReport", "Une entrée Mission Report doit référencer un report source (R-REP-02).");
        return new KnowledgeCentreEntry(id, category, cleanTitle, department, confidentiality, sourceReport, sourceMission, 0);
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static KnowledgeCentreEntry Rehydrate(
        EntryId id, KnowledgeCategory category, string title, Department? department,
        ConfidentialityLevel confidentiality, ReportId? sourceReport, MissionRef? sourceMission, int reuseCount)
        => new(id, category, title, department, confidentiality, sourceReport, sourceMission, reuseCount);

    /// <summary>Incrémente le compteur de réutilisation (US-082, KPI K8). Appelé uniquement après réutilisation autorisée aboutie.</summary>
    public void RegisterReuse() => ReuseCount++;
}

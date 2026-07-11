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

    /// <summary>
    /// Contenu texte lisible de l'entrée (E5 / T-E5-KNOWLEDGE-CONTENT-READ). ADDITIF, rétro-compatible : <c>null</c>
    /// = pas de corps disponible (aperçu métadonnées seul). Neutralisé au stockage par <see cref="KnowledgeText"/>
    /// (SEC-REQ-19 / ADR-013 : stockage inerte, échappement anti-injection appliqué au sink de sortie). Servi
    /// derrière la MÊME garde d'accès que la consultation (cloisonnement R-SRC-02 + confidentialité + Published R-REP-02).
    /// </summary>
    public string? Body { get; }

    private KnowledgeCentreEntry(
        EntryId id, KnowledgeCategory category, string title, Department? department,
        ConfidentialityLevel confidentiality, ReportId? sourceReport, MissionRef? sourceMission, int reuseCount,
        string? body)
    {
        Id = id;
        Category = category;
        Title = title;
        Department = department;
        Confidentiality = confidentiality;
        SourceReport = sourceReport;
        SourceMission = sourceMission;
        ReuseCount = reuseCount;
        Body = body;
    }

    /// <summary>Crée une entrée curée du Knowledge Centre. Le <paramref name="body"/> (contenu texte, E5) est OPTIONNEL et neutralisé au stockage.</summary>
    public static KnowledgeCentreEntry Create(
        EntryId id, KnowledgeCategory category, string? title, Department? department,
        ConfidentialityLevel confidentiality, ReportId? sourceReport = null, MissionRef? sourceMission = null,
        string? body = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        var cleanTitle = KnowledgeText.SanitizeRequired(title, "title");
        // Contenu texte OPTIONNEL neutralisé au stockage (SEC-REQ-19) : borne longue (corps ≠ titre), inerte.
        var cleanBody = KnowledgeText.SanitizeOptional(body, "body", KnowledgeText.MaxDescriptionLength);
        if (category == KnowledgeCategory.MissionReport && sourceReport is null)
            throw new KnowledgeValidationException("sourceReport", "Une entrée Mission Report doit référencer un report source (R-REP-02).");
        return new KnowledgeCentreEntry(id, category, cleanTitle, department, confidentiality, sourceReport, sourceMission, 0, cleanBody);
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static KnowledgeCentreEntry Rehydrate(
        EntryId id, KnowledgeCategory category, string title, Department? department,
        ConfidentialityLevel confidentiality, ReportId? sourceReport, MissionRef? sourceMission, int reuseCount,
        string? body = null)
        => new(id, category, title, department, confidentiality, sourceReport, sourceMission, reuseCount, body);

    /// <summary>Incrémente le compteur de réutilisation (US-082, KPI K8). Appelé uniquement après réutilisation autorisée aboutie.</summary>
    public void RegisterReuse() => ReuseCount++;
}

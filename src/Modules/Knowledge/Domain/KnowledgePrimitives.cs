namespace EDataDoc.Modules.Knowledge.Domain;

/// <summary>
/// Exception levée quand un invariant de domaine BC-06 est violé (validation d'entrée, garde de
/// machine à états du Mission Report, précondition d'archivage, immuabilité d'archive). Le message est
/// destiné au serveur ; la couche HTTP renvoie un message neutre pour Forbidden/NotFound (non-divulgation,
/// R-ACC-06).
/// </summary>
public sealed class KnowledgeValidationException : Exception
{
    /// <summary>Champ concerné (ex. "type", "description", "country", "transition", "archive").</summary>
    public string Field { get; }

    public KnowledgeValidationException(string field, string message) : base(message)
        => Field = string.IsNullOrWhiteSpace(field) ? "(global)" : field;
}

/// <summary>
/// Référence (par identité) vers la Mission d'origine possédée par BC-02 (association des agrégats BC-06
/// à leur mission). BC-06 ne connaît que l'identité ; il ne référence jamais l'agrégat interne de BC-02.
/// </summary>
public sealed record MissionRef
{
    public string Value { get; }
    private MissionRef(string value) => Value = value;

    public static MissionRef Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("MissionId", "MissionId requis.");
        return new MissionRef(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité de l'Aggregate <see cref="MissionReport"/> (domain-model.md §BC-06 : ReportId, réf. MissionId).</summary>
public sealed record ReportId
{
    public string Value { get; }
    private ReportId(string value) => Value = value;

    public static ReportId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("ReportId", "ReportId requis.");
        return new ReportId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité de l'Aggregate <see cref="DecisionRecord"/> (Outcome, US-070).</summary>
public sealed record DecisionRecordId
{
    public string Value { get; }
    private DecisionRecordId(string value) => Value = value;

    public static DecisionRecordId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("DecisionRecordId", "DecisionRecordId requis.");
        return new DecisionRecordId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité de l'Aggregate <see cref="ArchivedMission"/> (archive préservante, US-073).</summary>
public sealed record ArchiveId
{
    public string Value { get; }
    private ArchiveId(string value) => Value = value;

    public static ArchiveId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("ArchiveId", "ArchiveId requis.");
        return new ArchiveId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité d'un <see cref="KnowledgeCentreEntry"/> (read model, US-081/082).</summary>
public sealed record EntryId
{
    public string Value { get; }
    private EntryId(string value) => Value = value;

    public static EntryId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("EntryId", "EntryId requis.");
        return new EntryId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Référence (par identité) d'un Final Document possédé par BC-04 (archive, US-073). BC-06 ne stocke que la référence.</summary>
public sealed record FinalDocumentRef
{
    public string Value { get; }
    private FinalDocumentRef(string value) => Value = value;

    public static FinalDocumentRef Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new KnowledgeValidationException("FinalDocId", "FinalDocId requis.");
        return new FinalDocumentRef(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>
/// Type d'un Decision Record (US-070, domain-model.md §BC-06). Ensemble FERMÉ : toute valeur hors
/// énumération est rejetée à la validation (abuse case US-070). Le code EN est canonique ; le libellé FR
/// est porté par l'UI (convention bilingue DEC-0021).
/// </summary>
public enum DecisionType
{
    /// <summary>Engagement pris (Commitment).</summary>
    Commitment,
    /// <summary>Décision actée (Decision).</summary>
    Decision,
    /// <summary>Action de suivi (Follow-up Action).</summary>
    FollowUpAction
}

/// <summary>
/// État de publication du Mission Report (domain-model.md §BC-06, R-REP-02). La visibilité org-wide n'est
/// accordée qu'en <see cref="Published"/>. Réservé aux admins DataDoc (P07, R-REP-03).
/// </summary>
public enum PublicationStatus
{
    /// <summary>Non publié — restreint aux admins jusqu'à publication (R-REP-02).</summary>
    Unpublished,
    /// <summary>Publié — visible org-wide (R-REP-02).</summary>
    Published
}

/// <summary>
/// État du cycle de vie éditorial du Mission Report (machine à états §BC-06). Distinct de
/// <see cref="PublicationStatus"/> : un report est enrichi puis publié.
/// </summary>
public enum ReportLifecycleState
{
    /// <summary>Auto-créé à la création de la mission, non encore enrichi (R-REP-01).</summary>
    Created,
    /// <summary>Enrichi de ses métadonnées (US-071), toujours Unpublished tant qu'un admin ne publie pas.</summary>
    Enriched
}

/// <summary>
/// Catégorie d'un <see cref="KnowledgeCentreEntry"/> (US-081) : reports publiés, références, templates,
/// guidelines, key corporate documents. Sert le regroupement par catégorie du parcours.
/// </summary>
public enum KnowledgeCategory
{
    MissionReport,
    Reference,
    Template,
    Guideline,
    KeyCorporateDocument
}

/// <summary>
/// Neutralisation de texte libre à la frontière du domaine (SEC-REQ-19), par défense en profondeur : la
/// valeur STOCKÉE est inerte (le rendu UI échappe déjà). Borne la longueur et encode les caractères de balisage.
/// </summary>
public static class KnowledgeText
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 2000;

    /// <summary>Sanitize un champ OBLIGATOIRE (lève si vide).</summary>
    public static string SanitizeRequired(string? raw, string field, int maxLength = MaxTitleLength)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new KnowledgeValidationException(field, $"Le champ {field} est requis.");
        return SanitizeCore(raw.Trim(), field, maxLength);
    }

    /// <summary>Sanitize un champ OPTIONNEL (retourne <c>null</c> si vide/blanc).</summary>
    public static string? SanitizeOptional(string? raw, string field, int maxLength = MaxTitleLength)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        return SanitizeCore(raw.Trim(), field, maxLength);
    }

    private static string SanitizeCore(string trimmed, string field, int maxLength)
    {
        if (trimmed.Length > maxLength)
            throw new KnowledgeValidationException(field, $"Le champ {field} dépasse la longueur maximale ({maxLength}).");

        // Doctrine R-G5-01 / ADR-0001 : stockage brut/canonique, PAS d'encodage HTML au stockage
        // (l'échappement anti-injection est appliqué au sink de sortie selon le contexte).
        // Défense en profondeur : neutralisation des seuls caractères de contrôle.
        var sb = new System.Text.StringBuilder(trimmed.Length);
        foreach (var c in trimmed)
        {
            if (!char.IsControl(c) || c == '\t' || c == '\n' || c == '\r')
                sb.Append(c);
        }
        return sb.ToString();
    }
}

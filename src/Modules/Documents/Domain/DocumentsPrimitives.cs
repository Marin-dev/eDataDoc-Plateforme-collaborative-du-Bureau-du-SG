using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Documents.Domain;

/// <summary>
/// Exception levée quand un invariant de domaine BC-04 est violé (validation d'entrée, transition
/// d'état interdite — R-FIN-01/02/03/04). Le message est destiné au serveur ; la couche HTTP renvoie
/// un message neutre (non-divulgation) selon le <see cref="Field"/>.
/// </summary>
public sealed class DocumentsValidationException : Exception
{
    /// <summary>Champ ou concept concerné (ex. "DocumentType", "frozen", "SourceOfTruth", "contribution").</summary>
    public string Field { get; }

    public DocumentsValidationException(string field, string message) : base(message)
        => Field = string.IsNullOrWhiteSpace(field) ? "(global)" : field;
}

/// <summary>Identité de l'Aggregate <see cref="FinalDocument"/> (domain-model.md §BC-04 : FinalDocId).</summary>
public sealed record FinalDocId
{
    public string Value { get; }
    private FinalDocId(string value) => Value = value;

    public static FinalDocId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DocumentsValidationException("FinalDocId", "FinalDocId requis.");
        return new FinalDocId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité d'une <see cref="DocumentVersion"/> (entité interne de <see cref="FinalDocument"/>).</summary>
public sealed record DocumentVersionId
{
    public string Value { get; }
    private DocumentVersionId(string value) => Value = value;

    public static DocumentVersionId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DocumentsValidationException("DocumentVersionId", "DocumentVersionId requis.");
        return new DocumentVersionId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Référence (identité seule) d'une mission BC-02 — jamais l'agrégat lui-même (context-map ACL).</summary>
public sealed record MissionRef
{
    public string Value { get; }
    private MissionRef(string value) => Value = value;

    public static MissionRef Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DocumentsValidationException("MissionId", "MissionId requis.");
        return new MissionRef(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>
/// Référence (identité seule) d'une <see cref="Contribution"/> BC-03 consommée à l'assemblage. BC-04 ne
/// détient PAS la Contribution : il la lit via le port <c>IContributionCatalog</c> (langage publié BC-03).
/// </summary>
public sealed record ContributionRef
{
    public string Value { get; }
    private ContributionRef(string value) => Value = value;

    public static ContributionRef Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DocumentsValidationException("ContributionId", "ContributionId requis.");
        return new ContributionRef(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>
/// Type de document final (VO <c>DocumentType</c>, domain-model.md §BC-04). Ensemble FERMÉ. Code EN
/// canonique (convention bilingue DEC-0021) ; le libellé FR est porté par la couche UI.
/// </summary>
public enum DocumentType
{
    Speech,
    BriefingNote,
    TalkingPoints,
    KeyIssues,
    ContextDocument,
    Biography,
    Other
}

/// <summary>Critère de regroupement d'assemblage (VO <c>Grouping</c>, domain-model.md §BC-04). Ensemble FERMÉ.</summary>
public enum Grouping
{
    ByType,
    ByKeyTopic,
    ByMeeting,
    ByDepartment
}

/// <summary>Origine d'un <see cref="FinalDocument"/> : assemblé depuis des Contributions (R-FIN-02) ou uploadé (R-FIN-03).</summary>
public enum DocumentOrigin
{
    Assembled,
    Uploaded
}

/// <summary>
/// Clé de Source of Truth (R-FIN-01) : pour un couple (Mission, DocumentType[, Grouping]) donné, une SEULE
/// version est faisant foi. Deux FinalDocuments ne partagent jamais la même clé (un agrégat par clé).
/// </summary>
public sealed record SourceOfTruthKey(MissionRef Mission, DocumentType Type, Grouping Grouping)
{
    public override string ToString() => $"{Mission.Value}|{Type}|{Grouping}";
}

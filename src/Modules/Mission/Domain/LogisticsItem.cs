using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Mission.Domain;

/// <summary>
/// Entité <c>LogisticsItem</c> de l'agrégat <see cref="MissionWorkspace"/> (US-022, domain-model.md §BC-02).
///
/// Un LogisticsItem est toujours rattaché à exactement une mission (garanti par construction : il ne vit
/// qu'à l'intérieur de l'agrégat). Sa classification ne peut jamais être ABAISSÉE sous le plancher imposé
/// par son domaine (R-ACC-04) : les domaines RH/Finance/Protocole imposent C3 (Fortement confidentiel).
/// L'intitulé et le nom de fichier joint sont neutralisés (anti-XSS) et bornés.
/// </summary>
public sealed class LogisticsItem
{
    public LogisticsItemId Id { get; }
    public LogisticsType Type { get; }
    public LogisticsDomain Domain { get; }
    public string Label { get; }

    /// <summary>Classification effective (jamais inférieure au plancher du domaine — R-ACC-04).</summary>
    public ConfidentialityLevel Classification { get; }

    /// <summary>Nom de fichier du justificatif joint (neutralisé), si présent.</summary>
    public string? AttachedFileName { get; }

    private LogisticsItem(
        LogisticsItemId id, LogisticsType type, LogisticsDomain domain, string label,
        ConfidentialityLevel classification, string? attachedFileName)
    {
        Id = id;
        Type = type;
        Domain = domain;
        Label = label;
        Classification = classification;
        AttachedFileName = attachedFileName;
    }

    /// <summary>Plancher de confidentialité imposé par le domaine (R-ACC-04) : C3 pour RH/Finance/Protocole.</summary>
    public static ConfidentialityLevel DomainFloor(LogisticsDomain domain) => domain switch
    {
        LogisticsDomain.HR or LogisticsDomain.Finance or LogisticsDomain.Protocol
            => ConfidentialityLevel.HighlyConfidential,
        _ => ConfidentialityLevel.PublicInternal,
    };

    /// <summary>
    /// Crée un LogisticsItem. La classification demandée est RELEVÉE au plancher du domaine si nécessaire
    /// (jamais abaissée — R-ACC-04). Intitulé/fichier neutralisés et bornés (SEC-REQ-19).
    /// </summary>
    public static LogisticsItem Create(
        LogisticsItemId id, LogisticsType type, LogisticsDomain domain, string? label,
        ConfidentialityLevel requestedClassification, string? attachedFileName)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!Enum.IsDefined(type))
            throw new MissionValidationException("type", "Type de logistique hors de l'ensemble autorisé.");
        if (!Enum.IsDefined(domain))
            throw new MissionValidationException("domain", "Domaine de logistique hors de l'ensemble autorisé.");

        var safeLabel = MissionText.Sanitize(label, "label");
        var safeFile = attachedFileName is null ? null : MissionText.Sanitize(attachedFileName, "file", maxLength: 260);

        // La classification ne peut être abaissée sous le plancher du domaine (R-ACC-04).
        var floor = DomainFloor(domain);
        var effective = requestedClassification < floor ? floor : requestedClassification;

        return new LogisticsItem(id, type, domain, safeLabel, effective, safeFile);
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static LogisticsItem Rehydrate(
        LogisticsItemId id, LogisticsType type, LogisticsDomain domain, string label,
        ConfidentialityLevel classification, string? attachedFileName)
        => new(id, type, domain, label, classification, attachedFileName);
}

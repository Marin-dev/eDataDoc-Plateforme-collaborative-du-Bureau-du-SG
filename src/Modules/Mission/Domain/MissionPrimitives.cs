namespace EDataDoc.Modules.Mission.Domain;

/// <summary>
/// Exception levée quand un invariant de domaine BC-02 est violé (validation des entrées,
/// garde de cycle de vie, cloisonnement). Le message est destiné au serveur ; la couche HTTP
/// renvoie un message de champ neutre, sans fuite (non-divulgation, R-ACC-02/06).
/// </summary>
public sealed class MissionValidationException : Exception
{
    /// <summary>Champ concerné (ex. "EngagementId", "Title", "transition", "file", "domain").</summary>
    public string Field { get; }

    public MissionValidationException(string field, string message) : base(message)
        => Field = string.IsNullOrWhiteSpace(field) ? "(global)" : field;
}

/// <summary>Identité de l'Aggregate <see cref="MissionWorkspace"/> (domain-model.md §BC-02 : MissionId, 1:1 EngagementId).</summary>
public sealed record MissionId
{
    public string Value { get; }

    private MissionId(string value) => Value = value;

    public static MissionId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new MissionValidationException("MissionId", "MissionId requis.");
        return new MissionId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Référence (par identité) vers l'Engagement d'origine (BC-01, R-ENG-04). BC-02 ne connaît que l'identité.</summary>
public sealed record EngagementRef
{
    public string Value { get; }

    private EngagementRef(string value) => Value = value;

    public static EngagementRef Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new MissionValidationException("EngagementId", "EngagementId requis.");
        return new EngagementRef(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité d'un <see cref="LogisticsItem"/> (US-022).</summary>
public sealed record LogisticsItemId
{
    public string Value { get; }

    private LogisticsItemId(string value) => Value = value;

    public static LogisticsItemId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new MissionValidationException("LogisticsItemId", "LogisticsItemId requis.");
        return new LogisticsItemId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité du <see cref="MissionPackage"/> (US-060) et référence d'un Final Document (BC-04, par identité).</summary>
public sealed record PackageId
{
    public string Value { get; }
    private PackageId(string value) => Value = value;
    public static PackageId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new MissionValidationException("PackageId", "PackageId requis.");
        return new PackageId(value.Trim());
    }
    public override string ToString() => Value;
}

/// <summary>Référence (par identité) d'un Final Document possédé par BC-04. BC-02 ne stocke que la référence.</summary>
public sealed record FinalDocumentRef
{
    public string Value { get; }
    private FinalDocumentRef(string value) => Value = value;
    public static FinalDocumentRef Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new MissionValidationException("FinalDocId", "FinalDocId requis.");
        return new FinalDocumentRef(value.Trim());
    }
    public override string ToString() => Value;
}

/// <summary>
/// Domaine métier d'un matériau de logistique (US-022, R-ACC-04). Les domaines RH/Finance/Protocole
/// imposent une confidentialité C3 (Fortement confidentiel) et un cloisonnement par rôle habilité.
/// Le code EN est canonique ; le libellé FR est porté par la couche UI (convention bilingue DEC-0021).
/// </summary>
public enum LogisticsDomain
{
    /// <summary>Voyage / programme / matériaux généraux (non C3).</summary>
    General,
    /// <summary>Ressources humaines — cloisonné C3 (R-ACC-04).</summary>
    HR,
    /// <summary>Finance — cloisonné C3 (R-ACC-04).</summary>
    Finance,
    /// <summary>Protocole — cloisonné C3 (R-ACC-04).</summary>
    Protocol
}

/// <summary>Nature d'un matériau de logistique (voyage, programme, matériau, justificatif). Ensemble fermé.</summary>
public enum LogisticsType
{
    Travel,       // Voyage & infos pratiques
    Programme,    // Programme
    Material,     // Matériaux
    Receipt       // Justificatif
}

/// <summary>
/// État du Mission Report rattaché (R-REP-01 : auto-créé au provisioning ; R-MIS-03 : archivage
/// exige un report « renseigné »). Le Report réel est possédé par BC-06 ; BC-02 ne suit qu'une
/// référence et l'état minimal nécessaire à ses gardes.
/// </summary>
public enum MissionReportState
{
    /// <summary>Auto-créé au provisioning, non encore renseigné (Unpublished, R-REP-01).</summary>
    Created,
    /// <summary>Renseigné post-mission (condition d'archivage R-MIS-03).</summary>
    Populated
}

/// <summary>
/// Normalisation de texte libre à la frontière du domaine (SEC-REQ-19).
/// Doctrine anti-injection (R-G5-01, ADR-0001) : la valeur est stockée <b>brute et canonique</b> ;
/// l'échappement est appliqué au <b>sink de sortie</b> (React pour le HTML, System.Text.Json pour le
/// transport, OpenXML pour le XML/Word), jamais au stockage. Défense en profondeur au stockage =
/// bornage de longueur + neutralisation des caractères de contrôle.
/// </summary>
public static class MissionText
{
    public const int MaxTitleLength = 200;

    public static string Sanitize(string? raw, string field, int maxLength = MaxTitleLength)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new MissionValidationException(field, $"Le champ {field} est requis.");

        var trimmed = raw.Trim();
        if (trimmed.Length > maxLength)
            throw new MissionValidationException(field, $"Le champ {field} dépasse la longueur maximale ({maxLength}).");

        // Stockage brut/canonique : PAS d'encodage HTML (échappement au sink de sortie).
        // Neutralisation des seuls caractères de contrôle (hors tabulation/retour à la ligne).
        var sb = new System.Text.StringBuilder(trimmed.Length);
        foreach (var c in trimmed)
        {
            if (!char.IsControl(c) || c == '\t' || c == '\n' || c == '\r')
                sb.Append(c);
        }
        return sb.ToString();
    }
}

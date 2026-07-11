using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Requests.Domain;

/// <summary>
/// Exception levée quand un invariant de domaine BC-03 est violé (validation des entrées, transitions
/// d'état interdites — US-030/032/033/034/035). Le message est destiné au serveur ; la couche HTTP
/// renvoie un message de champ neutre, sans fuite (non-divulgation).
/// </summary>
public sealed class RequestsValidationException : Exception
{
    /// <summary>Champ ou concept concerné (ex. "Title", "TargetDepartments", "SendBy", "DraftStatus").</summary>
    public string Field { get; }

    public RequestsValidationException(string field, string message) : base(message)
        => Field = string.IsNullOrWhiteSpace(field) ? "(global)" : field;
}

/// <summary>Identité de l'Aggregate <see cref="InputRequest"/> (domain-model.md §BC-03 : RequestId).</summary>
public sealed record RequestId
{
    public string Value { get; }
    private RequestId(string value) => Value = value;

    public static RequestId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new RequestsValidationException("RequestId", "RequestId requis.");
        return new RequestId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité d'un <see cref="DraftDocument"/> (R-INP-02 : un Draft par Department ciblée).</summary>
public sealed record DraftId
{
    public string Value { get; }
    private DraftId(string value) => Value = value;

    public static DraftId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new RequestsValidationException("DraftId", "DraftId requis.");
        return new DraftId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Identité d'une <see cref="Contribution"/> (réf. DraftId/RequestId/Department).</summary>
public sealed record ContributionId
{
    public string Value { get; }
    private ContributionId(string value) => Value = value;

    public static ContributionId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new RequestsValidationException("ContributionId", "ContributionId requis.");
        return new ContributionId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>Référence (identité seule) d'une mission BC-02 portée par une InputRequest — jamais l'agrégat lui-même.</summary>
public sealed record MissionRef
{
    public string Value { get; }
    private MissionRef(string value) => Value = value;

    public static MissionRef Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new RequestsValidationException("MissionId", "MissionId requis.");
        return new MissionRef(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>
/// État d'un <see cref="DraftDocument"/> — ensemble FERMÉ (VO <c>DraftStatus</c>, machine à états
/// domain-model.md §BC-03). Le code EN est canonique (convention bilingue DEC-0021) ; le libellé FR
/// est porté par la couche UI. « En retard / Overdue » n'est PAS un statut : c'est une dérivation de
/// <see cref="Deadline"/> sur un Draft encore <see cref="Pending"/> (US-036).
/// </summary>
public enum DraftStatus
{
    /// <summary>En attente de contribution (état initial d'un Draft — R-INP-02).</summary>
    Pending,

    /// <summary>Contribution soumise (=> crée une Contribution, R-CON-01).</summary>
    Submitted,

    /// <summary>Aucune contribution prévue — clôture propre sans Contribution (R-INP-04, US-033).</summary>
    NoInputsIntended,

    /// <summary>Annulé par le DataDoc — transition d'état, jamais suppression physique (R-INP-03, US-035).</summary>
    CancelledByDataDoc
}

/// <summary>
/// Échéance de remise (VO <c>Deadline</c>). Doit être future à la création de la demande (US-030).
/// La comparaison « en retard » s'appuie sur une horloge SERVEUR (jamais l'horloge client — US-036/US-002).
/// </summary>
public sealed record Deadline
{
    public DateTimeOffset SendBy { get; }
    private Deadline(DateTimeOffset sendBy) => SendBy = sendBy;

    /// <summary>Crée une échéance en exigeant qu'elle soit strictement future par rapport à <paramref name="now"/>.</summary>
    public static Deadline Create(DateTimeOffset sendBy, DateTimeOffset now)
    {
        if (sendBy <= now)
            throw new RequestsValidationException("SendBy", "L'échéance (SendBy) doit être une date future.");
        return new Deadline(sendBy);
    }

    /// <summary>Reconstruit une échéance déjà validée (persistance) sans re-vérifier la future-ité.</summary>
    public static Deadline Rehydrate(DateTimeOffset sendBy) => new(sendBy);

    /// <summary>Échéance dépassée à l'instant serveur donné ?</summary>
    public bool IsOverdue(DateTimeOffset now) => now > SendBy;

    public override string ToString() => SendBy.ToString("u");
}

/// <summary>
/// Normalisation de texte libre à la frontière du domaine (SEC-REQ-19, AB-08).
/// Doctrine anti-injection (R-G5-01, ADR-0001) : la valeur est stockée <b>brute et canonique</b> ;
/// l'échappement anti-injection est appliqué au <b>sink de sortie</b> selon le contexte
/// (React échappe le HTML/DOM, System.Text.Json échappe le transport JSON, OpenXML échappe le XML/Word),
/// jamais au stockage. Encoder au stockage produirait un double-encodage à l'affichage (React ré-échappe
/// le <c>&amp;</c>) et corromprait les documents Word générés (le sink OpenXML n'est pas un contexte HTML).
/// Défense en profondeur au stockage = bornage de longueur + neutralisation des caractères de contrôle,
/// SANS encodage HTML.
/// </summary>
public static class RequestsText
{
    public const int MaxTitleLength = 200;
    public const int MaxLongTextLength = 4000;

    /// <summary>Version bornée et canonique d'un texte OBLIGATOIRE. Lève si vide ou trop long.</summary>
    public static string SanitizeRequired(string? raw, string field, int maxLength = MaxTitleLength)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new RequestsValidationException(field, $"Le champ {field} est requis.");
        return SanitizeCore(raw, field, maxLength);
    }

    /// <summary>Version bornée et canonique d'un texte OPTIONNEL. Renvoie null si absent.</summary>
    public static string? SanitizeOptional(string? raw, string field, int maxLength = MaxLongTextLength)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        return SanitizeCore(raw, field, maxLength);
    }

    private static string SanitizeCore(string raw, string field, int maxLength)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length > maxLength)
            throw new RequestsValidationException(field, $"Le champ {field} dépasse la longueur maximale ({maxLength}).");

        // Stockage brut/canonique : PAS d'encodage HTML (évite le double-encodage à la sortie).
        // Neutralisation des seuls caractères de contrôle (hors tabulation/retour à la ligne).
        return TextNeutralization.StripControlCharacters(trimmed);
    }
}

/// <summary>
/// Neutralisation des caractères de contrôle à la frontière de stockage (défense en profondeur).
/// N'échappe PAS le balisage : l'échappement anti-injection est la responsabilité du sink de sortie
/// (R-G5-01 / ADR-0001).
/// </summary>
internal static class TextNeutralization
{
    /// <summary>Retire les caractères de contrôle C0/C1 en préservant tabulation, LF et CR.</summary>
    public static string StripControlCharacters(string value)
    {
        var sb = new System.Text.StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (!char.IsControl(c) || c == '\t' || c == '\n' || c == '\r')
                sb.Append(c);
        }
        return sb.ToString();
    }
}

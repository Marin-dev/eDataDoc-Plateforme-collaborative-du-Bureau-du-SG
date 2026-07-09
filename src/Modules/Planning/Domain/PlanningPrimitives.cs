using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Planning.Domain;

/// <summary>
/// Exception levée quand un invariant de domaine BC-01 est violé (validation des entrées, US-011/012/023).
/// Le message est destiné au serveur ; la couche HTTP renvoie un message de champ neutre, sans fuite.
/// </summary>
public sealed class PlanningValidationException : Exception
{
    /// <summary>Champ concerné (ex. "DateRange", "Title", "EngagementType", "rationale", "slot").</summary>
    public string Field { get; }

    public PlanningValidationException(string field, string message) : base(message)
        => Field = string.IsNullOrWhiteSpace(field) ? "(global)" : field;
}

/// <summary>Identité de l'Aggregate <see cref="Engagement"/> (domain-model.md §BC-01 : EngagementId).</summary>
public sealed record EngagementId
{
    public string Value { get; }

    private EngagementId(string value) => Value = value;

    public static EngagementId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new PlanningValidationException("EngagementId", "EngagementId requis.");
        return new EngagementId(value.Trim());
    }

    /// <summary>Nouvelle identité (déléguée à un fournisseur d'identité pour rester déterministe en test).</summary>
    public static EngagementId New(Func<string> idFactory) => Of(idFactory());

    public override string ToString() => Value;
}

/// <summary>Identité d'un <see cref="Meeting"/> (ADR-037 : deux liens optionnels, invariant R-MTG-01).</summary>
public sealed record MeetingId
{
    public string Value { get; }

    private MeetingId(string value) => Value = value;

    public static MeetingId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new PlanningValidationException("MeetingId", "MeetingId requis.");
        return new MeetingId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>
/// Référence (par identité) vers une Mission (BC-02) portée par une <see cref="Meeting"/> (R-MTG-03/04).
/// BC-01 ne connaît la Mission QUE par son identité (frontière de BC : jamais de FK inter-module dure).
/// Type distinct de <c>Mission.Domain.MissionId</c> ; la valeur est la même chaîne canonique.
/// </summary>
public sealed record MeetingMissionId
{
    public string Value { get; }

    private MeetingMissionId(string value) => Value = value;

    public static MeetingMissionId Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new PlanningValidationException("MissionId", "MissionId requis.");
        return new MeetingMissionId(value.Trim());
    }

    public override string ToString() => Value;
}

/// <summary>
/// Type d'engagement — ensemble FERMÉ {Visite, Réunion, Événement haut niveau} (US-011, domain-model.md §BC-01).
/// Le code EN est canonique (convention bilingue DEC-0021) ; le libellé FR est porté par la couche UI.
/// </summary>
public enum EngagementType
{
    Visit,          // Visite
    Meeting,        // Réunion
    HighLevelEvent  // Événement haut niveau
}

/// <summary>
/// État de la décision d'engagement (VO <see cref="EngagementDecision"/>, machine à états domain-model.md §BC-01).
/// Pending → Approved (garde P02) / Declined. Approved/Declined sont terminaux pour la décision courante.
/// </summary>
public enum DecisionStatus
{
    Pending,
    Approved,
    Declined
}

/// <summary>
/// Normalisation de texte libre à la frontière du domaine (SEC-REQ-19).
/// Doctrine anti-injection (R-G5-01, ADR-0001) : la valeur est stockée <b>brute et canonique</b> ;
/// l'échappement anti-injection est appliqué au <b>sink de sortie</b> selon le contexte (React pour le
/// HTML/DOM, System.Text.Json pour le transport, OpenXML pour le XML/Word), jamais au stockage.
/// Défense en profondeur au stockage = bornage de longueur + neutralisation des caractères de contrôle.
/// </summary>
public static class PlanningText
{
    public const int MaxTitleLength = 200;

    /// <summary>
    /// Renvoie une version bornée et canonique du texte. Lève <see cref="PlanningValidationException"/>
    /// si le texte est vide ou dépasse <paramref name="maxLength"/>.
    /// </summary>
    public static string Sanitize(string? raw, string field, int maxLength = MaxTitleLength)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new PlanningValidationException(field, $"Le champ {field} est requis.");

        var trimmed = raw.Trim();
        if (trimmed.Length > maxLength)
            throw new PlanningValidationException(field, $"Le champ {field} dépasse la longueur maximale ({maxLength}).");

        // Stockage brut/canonique : PAS d'encodage HTML (l'échappement est fait au sink de sortie).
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

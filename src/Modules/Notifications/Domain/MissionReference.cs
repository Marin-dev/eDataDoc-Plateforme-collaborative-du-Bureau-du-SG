namespace EDataDoc.Modules.Notifications.Domain;

/// <summary>
/// Référence de mission portée par une notification (Value Object). Sert de clé de regroupement
/// anti-surcharge (RUX6 : les notifications d'une même mission sont groupées, jamais un flux plat).
///
/// R-NOT-01 : ne contient que l'identifiant de la mission et un libellé d'affichage NON sensible
/// (le nom/code de la mission autorisée), jamais de contenu documentaire ni d'extrait C2/C3.
/// Le libellé est borné pour rester une métadonnée (garde-fou anti-fuite).
/// </summary>
public sealed record MissionReference
{
    /// <summary>Longueur max du libellé — garde-fou : une métadonnée, pas du contenu (R-NOT-01).</summary>
    public const int MaxLabelLength = 160;

    /// <summary>Identifiant stable de la mission (clé de regroupement RUX6).</summary>
    public string MissionId { get; }

    /// <summary>Libellé d'affichage non sensible de la mission autorisée.</summary>
    public string Label { get; }

    private MissionReference(string missionId, string label)
    {
        MissionId = missionId;
        Label = label;
    }

    public static MissionReference Create(string missionId, string? label)
    {
        if (string.IsNullOrWhiteSpace(missionId))
            throw new NotificationValidationException("La référence de mission (MissionId) est obligatoire (regroupement RUX6).");

        var safeLabel = (label ?? string.Empty).Trim();
        if (safeLabel.Length > MaxLabelLength)
            throw new NotificationValidationException(
                $"Le libellé de mission dépasse {MaxLabelLength} caractères : seule une métadonnée non sensible est autorisée (R-NOT-01).");

        return new MissionReference(missionId.Trim(), safeLabel);
    }
}

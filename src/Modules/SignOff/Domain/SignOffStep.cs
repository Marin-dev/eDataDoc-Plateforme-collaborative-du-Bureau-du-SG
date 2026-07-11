namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>
/// Une étape d'approbation du workflow (Value Object immuable). Le workflow est de profondeur
/// **1..N configurable** (R-SGN-04 / DEC-0016) : mono-étape par défaut, preset DSG→SGM à 2 étapes.
///
/// Chaque étape exige un rôle approbateur habilité (<see cref="RequiredApproverRole"/>, code EN
/// stable « P02 »/« P03 »…). L'éligibilité effective d'un acteur à décider l'étape est vérifiée
/// **côté serveur** par la garde d'accès (port <see cref="Application.Ports.ISignOffAuthorization"/>,
/// SEC-REQ-05) — l'étape ne fait que déclarer le rôle attendu.
/// </summary>
public sealed record SignOffStep
{
    /// <summary>Position 1-based de l'étape dans le workflow (« Étape k/n »).</summary>
    public int Index { get; }

    /// <summary>Code de rôle approbateur attendu à cette étape (ex. « P02 », « P03 »).</summary>
    public string RequiredApproverRole { get; }

    private SignOffStep(int index, string requiredApproverRole)
    {
        Index = index;
        RequiredApproverRole = requiredApproverRole;
    }

    public static SignOffStep Create(int index, string requiredApproverRole)
    {
        if (index < 1)
            throw new SignOffValidationException("L'index d'étape de Sign-off est 1-based (>= 1).");
        if (string.IsNullOrWhiteSpace(requiredApproverRole))
            throw new SignOffValidationException("Le rôle approbateur d'une étape est obligatoire.");

        return new SignOffStep(index, requiredApproverRole.Trim());
    }
}

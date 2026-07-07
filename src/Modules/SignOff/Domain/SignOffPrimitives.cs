namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>
/// Nature de la cible d'un Sign-off (domain-model.md §BC-05 : cible = FinalDocId@version
/// **ou** MissionPackage@version). Le workflow d'approbation est identique quelle que soit la
/// granularité (US-050 couvre les deux).
/// </summary>
public enum SignOffTargetKind
{
    /// <summary>Un document final unique (speech, briefing note, talking point…).</summary>
    FinalDocument,

    /// <summary>Le package de mission consolidé (ensemble des documents finaux).</summary>
    MissionPackage
}

/// <summary>
/// Cible **exacte et versionnée** d'un Sign-off (Value Object immuable).
///
/// L'identité porte toujours la version : <c>FinalDocId@version</c> ou <c>MissionPackage@version</c>
/// (domain-model.md §BC-05). C'est le socle des invariants critiques d'audit :
/// <list type="bullet">
///   <item>R-SGN-01 : la transmission exige un Sign-off approuvé sur **cette version exacte**.</item>
///   <item>R-SGN-03 : une nouvelle version ⇒ une cible différente ⇒ un nouveau Sign-off.</item>
/// </list>
/// <see cref="MissionId"/> rattache la cible à sa mission (regroupement notifications RUX6,
/// cloisonnement d'accès, trace d'audit) — référence d'identité inter-BC, pas de contenu embarqué.
/// </summary>
public sealed record SignOffTarget
{
    public SignOffTargetKind Kind { get; }

    /// <summary>Identité de la cible (FinalDocId ou PackageId), non vide.</summary>
    public string TargetId { get; }

    /// <summary>Version figée exacte (R-FIN-04), non vide. L'approbation y est liée de façon terminale.</summary>
    public string Version { get; }

    /// <summary>Mission de rattachement (référence d'identité inter-BC), non vide.</summary>
    public string MissionId { get; }

    private SignOffTarget(SignOffTargetKind kind, string targetId, string version, string missionId)
    {
        Kind = kind;
        TargetId = targetId;
        Version = version;
        MissionId = missionId;
    }

    public static SignOffTarget Create(SignOffTargetKind kind, string targetId, string version, string missionId)
    {
        if (string.IsNullOrWhiteSpace(targetId))
            throw new SignOffValidationException("L'identité de la cible du Sign-off est obligatoire.");
        if (string.IsNullOrWhiteSpace(version))
            throw new SignOffValidationException("La version de la cible du Sign-off est obligatoire (R-FIN-04 : version figée).");
        if (string.IsNullOrWhiteSpace(missionId))
            throw new SignOffValidationException("La mission de rattachement de la cible est obligatoire.");

        return new SignOffTarget(kind, targetId.Trim(), version.Trim(), missionId.Trim());
    }

    /// <summary>Type de cible pour la trace d'audit (« FinalDocument » / « Package »).</summary>
    public string AuditTargetType => Kind == SignOffTargetKind.MissionPackage ? "Package" : "FinalDocument";

    /// <summary>Référence lisible <c>TargetId@Version</c> (jamais du contenu sensible).</summary>
    public string Reference => $"{TargetId}@{Version}";

    public override string ToString() => Reference;
}

/// <summary>
/// Niveau de confidentialité hérité de la version cible (C0/C1 · C2 · C3). Aligné sur BC-08
/// (<c>ConfidentialityLevel</c>) mais défini localement pour garder le module auto-contenu :
/// BC-05 n'a pas de dépendance de compilation vers BC-08 ; la garde d'accès réelle est appelée
/// par PORT (<see cref="Application.Ports.ISignOffAuthorization"/>). Le Sign-off ne fait que
/// **transporter** la classification de sa cible vers la trace (SEC-REQ) et les notifications (R-NOT-01).
/// </summary>
public enum SignOffConfidentiality
{
    /// <summary>C0/C1 — Public ou Interne large.</summary>
    PublicInternal = 0,

    /// <summary>C2 — Confidentiel.</summary>
    Confidential = 1,

    /// <summary>C3 — Fortement confidentiel (cloisonnement renforcé).</summary>
    HighlyConfidential = 2
}

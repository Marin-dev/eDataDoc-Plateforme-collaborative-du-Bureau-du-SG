namespace EDataDoc.Modules.Audit.Domain;

/// <summary>
/// Référence (Value Object) à l'objet métier concerné par l'événement.
///
/// SEC-REQ-18 : ne contient que des **références/métadonnées non sensibles** (type + identité
/// + version), jamais le contenu documentaire ni de donnée C3. Les liens inter-BC sont des
/// **références d'identité** (MissionId, FinalDocId@version…), conformément au context-map
/// (pas de FK ni de contenu embarqué).
/// </summary>
public sealed record AuditTargetRef
{
    /// <summary>Type de cible : « Mission », « FinalDocument », « MissionReport », « Package »…</summary>
    public string TargetType { get; }

    /// <summary>Identité de la cible (ex. MissionId, FinalDocId). Non nulle.</summary>
    public string TargetId { get; }

    /// <summary>Version concernée (R-MIS-05 / R-SGN-02), optionnelle selon l'événement.</summary>
    public string? Version { get; }

    private AuditTargetRef(string targetType, string targetId, string? version)
    {
        TargetType = targetType;
        TargetId = targetId;
        Version = version;
    }

    public static AuditTargetRef Create(string targetType, string targetId, string? version = null)
    {
        if (string.IsNullOrWhiteSpace(targetType))
            throw new AuditValidationException("Le type de la cible d'audit est obligatoire.");
        if (string.IsNullOrWhiteSpace(targetId))
            throw new AuditValidationException("L'identité de la cible d'audit est obligatoire.");

        return new AuditTargetRef(
            targetType.Trim(),
            targetId.Trim(),
            string.IsNullOrWhiteSpace(version) ? null : version.Trim());
    }

    public static AuditTargetRef Rehydrate(string targetType, string targetId, string? version) =>
        new(targetType, targetId, version);
}

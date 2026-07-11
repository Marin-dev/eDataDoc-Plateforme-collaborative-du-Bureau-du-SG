namespace EDataDoc.Modules.Audit.Application;

/// <summary>
/// Critères de lecture du journal (filtrage par périmètre). Le filtrage effectif par droits
/// est appliqué côté serveur (garde d'accès + périmètre), jamais post-filtré côté client.
/// </summary>
public sealed record AuditTrailQuery
{
    /// <summary>Restreint aux événements d'une mission (référence d'identité). Optionnel.</summary>
    public string? MissionId { get; init; }

    /// <summary>Restreint à une cible précise (ex. FinalDocId). Optionnel.</summary>
    public string? TargetId { get; init; }

    /// <summary>
    /// US-053 (R-AUDIT-09) : restreint à la VERSION figée exacte concernée (ex. « v3 »). Optionnel.
    /// Chaque décision d'approbation relie une entrée à la version faisant foi (R-SGN-02) : ce filtre
    /// répond à « voir toutes les traces de la version X ». Borné en longueur côté frontière HTTP.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// US-053 (R-AUDIT-09) : restreint à une ÉTAPE du workflow, matérialisée par le code d'événement
    /// significatif du catalogue fermé BC-10 (ex. « ApprovalRequested » = demande de sign-off,
    /// « ApprovalGranted »/« ChangesRequested »/« ApprovalRejected » = décisions d'étape). Le code est
    /// VALIDÉ contre le catalogue fermé à la frontière HTTP (un code inconnu est ignoré, jamais appliqué).
    /// Optionnel.
    /// </summary>
    public string? EventTypeCode { get; init; }

    /// <summary>Nombre maximal d'entrées retournées (pagination simple). Défaut 100, borné à 500.</summary>
    public int MaxResults { get; init; } = 100;

    public int NormalizedMaxResults => Math.Clamp(MaxResults, 1, 500);
}

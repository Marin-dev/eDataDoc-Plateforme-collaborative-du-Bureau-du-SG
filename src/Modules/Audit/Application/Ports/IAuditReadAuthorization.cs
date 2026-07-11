namespace EDataDoc.Modules.Audit.Application.Ports;

/// <summary>
/// POINT D'INTÉGRATION inter-BC (US-004 ↔ US-003 / BC-08).
///
/// La lecture du journal est réservée aux rôles habilités (P07 / audit) via la **garde
/// d'accès serveur** possédée par BC-08. BC-10 ne réécrit pas la garde : il en dépend par ce
/// port (consumer-side). BC-08 fournit l'implémentation au câblage transverse. En test, ce
/// port est doublé pour couvrir le cas « permission refusée » (403 sans fuite).
/// </summary>
public interface IAuditReadAuthorization
{
    /// <summary>
    /// Retourne vrai si le contexte courant est autorisé à lire le journal d'audit pour le
    /// périmètre demandé. Ne révèle rien du contenu en cas de refus (SEC-REQ, US-004).
    /// </summary>
    Task<bool> CanReadAuditTrailAsync(AuditReadContext context, CancellationToken cancellationToken);
}

/// <summary>
/// Contexte d'autorisation résolu **côté serveur** (profil/rôle courant + périmètre demandé).
/// </summary>
public sealed record AuditReadContext(string ActorId, string Role, string? MissionScope);

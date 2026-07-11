using EDataDoc.Modules.Audit.Domain;

namespace EDataDoc.Modules.Audit.Application.Ports;

/// <summary>
/// Port de persistance du journal d'audit. **Append-only par contrat** : ce port n'expose
/// que l'ajout et la lecture — aucune méthode de mise à jour ni de suppression n'existe
/// (SEC-REQ-15 / AB-11). L'implémentation d'infrastructure renforce cette garantie
/// (contrainte d'unicité + garde SaveChanges + droits SQL insert-only).
/// </summary>
public interface IAuditTrailStore
{
    /// <summary>
    /// Ajoute une entrée si sa clé d'idempotence est inédite ; sinon ne fait rien
    /// (exactly-once, RT-03). L'insertion est atomique vis-à-vis de la clé d'idempotence.
    /// </summary>
    Task<AuditAppendResult> AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken);

    /// <summary>
    /// Lit le journal filtré par le périmètre demandé. L'autorisation de lecture est vérifiée
    /// **en amont** (couche application) — ce port suppose un appel déjà autorisé.
    /// </summary>
    Task<IReadOnlyList<AuditEvent>> QueryAsync(AuditTrailQuery query, CancellationToken cancellationToken);
}

/// <summary>Résultat d'un append idempotent.</summary>
public enum AuditAppendResult
{
    /// <summary>Nouvelle entrée écrite.</summary>
    Appended = 0,

    /// <summary>Événement déjà journalisé (clé d'idempotence connue) — aucun doublon créé.</summary>
    AlreadyRecorded = 1,
}

using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application.Ports;

/// <summary>
/// PORT vers le **journal d'audit append-only** (contrat transverse BC-10, US-004 / US-053).
/// BC-05 DÉPEND de ce port (il y écrit chaque décision d'approbation et chaque demande) mais NE
/// l'implémente PAS : l'adaptateur réel append-only (index d'idempotence, droits insert-only,
/// immutabilité SEC-REQ-15 / R-AUD-01) appartient à la lane BC-10.
///
/// **Append-only par contrat** : ce port n'expose QUE l'ajout — aucune méthode d'update/delete
/// n'existe (AB-11 impossible). L'horodatage d'écriture est imposé côté BC-10 par l'horloge serveur ;
/// BC-05 fournit l'horodatage **métier** de la décision (déjà serveur, SEC-REQ-17) et une clé
/// d'idempotence déterministe (exactly-once au rejeu).
/// </summary>
public interface ISignOffAuditSink
{
    /// <summary>Journalise un événement de Sign-off de façon idempotente et append-only.</summary>
    Task RecordAsync(SignOffAuditRecord record, CancellationToken cancellationToken = default);
}

/// <summary>
/// Enregistrement d'audit d'un événement de Sign-off (métadonnées non sensibles uniquement,
/// SEC-REQ-18). Relie une décision/demande à la **version figée exacte** (R-SGN-02).
/// </summary>
public sealed record SignOffAuditRecord
{
    /// <summary>Clé déterministe d'idempotence (exactly-once). Ex. <c>signoff-&lt;id&gt;-step&lt;k&gt;-&lt;verdict&gt;</c>.</summary>
    public required string IdempotencyKey { get; init; }

    /// <summary>Code canonique EN de l'événement (ApprovalRequested / ApprovalGranted / ChangesRequested / ApprovalRejected).</summary>
    public required string EventCode { get; init; }

    /// <summary>Acteur résolu serveur (qui).</summary>
    public required string ActorId { get; init; }

    /// <summary>Rôle de l'acteur (traçabilité).</summary>
    public required string ActorRole { get; init; }

    /// <summary>Cible versionnée (quelle version exacte).</summary>
    public required SignOffTarget Target { get; init; }

    /// <summary>Horodatage **serveur** de l'événement métier (quand — SEC-REQ-17, jamais client).</summary>
    public required DateTimeOffset OccurredAt { get; init; }

    /// <summary>Résumé court, métadonnées uniquement (motif de renvoi/rejet borné) — pas de contenu documentaire.</summary>
    public string? Summary { get; init; }
}

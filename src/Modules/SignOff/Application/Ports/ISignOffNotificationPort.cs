using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application.Ports;

/// <summary>
/// PORT vers le **centre de notifications** (contrat transverse BC-09, US-005 / US-037). BC-05
/// DÉPEND de ce port (il émet une notification à chaque décision) mais NE l'implémente PAS :
/// l'adaptateur réel appartient à la lane BC-09 (<c>NotificationEmitter</c>).
///
/// Contrainte projet : notifications **uniquement via la plateforme** (aucun email/canal externe —
/// G0 q8). R-NOT-01 : aucune donnée sensible superflue (le port ne transporte que des références
/// et un type d'événement). Idempotence via la clé (exactly-once au rejeu).
/// </summary>
public interface ISignOffNotificationPort
{
    /// <summary>Émet une notification de décision de Sign-off, de façon idempotente.</summary>
    Task NotifyAsync(SignOffNotification notification, CancellationToken cancellationToken = default);
}

/// <summary>Notification de Sign-off (métadonnées non sensibles — R-NOT-01).</summary>
public sealed record SignOffNotification
{
    public required string IdempotencyKey { get; init; }

    /// <summary>Code de type de notification (ApprovalGranted / ChangesRequested / ApprovalRejected).</summary>
    public required string TypeCode { get; init; }

    public required SignOffTarget Target { get; init; }

    /// <summary>Destinataire personnel explicite (ex. le demandeur pour un renvoi) ; null = audience de portée.</summary>
    public string? RecipientProfileId { get; init; }

    /// <summary>Confidentialité de la cible (C3 → habilitation requise côté BC-09).</summary>
    public required SignOffConfidentiality Confidentiality { get; init; }
}

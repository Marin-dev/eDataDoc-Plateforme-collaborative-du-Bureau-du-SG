using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Notifications.Infrastructure;

/// <summary>
/// Modèle de persistance (EF Core) d'une notification. Séparé du domaine pour garder celui-ci libre
/// de toute dépendance d'infrastructure. Ne contient QUE des métadonnées (R-NOT-01) : aucun contenu
/// documentaire, aucun lien externe. Traduit vers/depuis <see cref="Domain.Notification"/>.
/// </summary>
public sealed class NotificationRecord
{
    public Guid NotificationId { get; set; }
    public string IdempotencyKey { get; set; } = default!;
    public string TypeCode { get; set; } = default!;
    public string MissionId { get; set; } = default!;
    public string MissionLabel { get; set; } = default!;
    public string BoundedContext { get; set; } = default!;

    /// <summary>Code de la Department propriétaire, ou null pour une portée mission.</summary>
    public string? OwnerDepartment { get; set; }

    public ConfidentialityLevel Confidentiality { get; set; }

    /// <summary>Destinataire personnel explicite, ou null pour une audience de portée.</summary>
    public string? RecipientProfileId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

namespace EDataDoc.Modules.Notifications.Domain;

/// <summary>
/// Type d'événement notifié dans la plateforme (Value Object).
///
/// Catalogue FERMÉ, aligné sur les événements du domaine consommés par BC-09
/// (domain-model.md §BC-09) et couverts par US-005 / US-037 :
/// <list type="bullet">
///   <item>demande reçue (<see cref="InputRequestReceived"/>) — BC-03.</item>
///   <item>soumission (<see cref="ContributionSubmitted"/>) — BC-03.</item>
///   <item>échéance approchante (<see cref="RequestDeadlineApproaching"/>) — BC-03.</item>
///   <item>décision d'approbation (<see cref="ApprovalGranted"/> / <see cref="ChangesRequested"/> /
///     <see cref="ApprovalRejected"/>) — BC-05.</item>
/// </list>
///
/// Le <see cref="Code"/> est un identifiant canonique EN, stable et NON sensible : il ne porte
/// aucun contenu documentaire (R-NOT-01). Le libellé FR affiché est calculé côté front
/// (voir <c>notificationLabels.ts</c>, convention bilingue DEC-0021), jamais recomposé ici.
/// Toute émission valide son type via <see cref="FromCode"/> (validation des entrées, US-037).
/// </summary>
public sealed record NotificationType
{
    public string Code { get; }

    private NotificationType(string code) => Code = code;

    /// <summary>Une demande d'inputs a été adressée à la Department (côté contributeur) — BC-03.</summary>
    public static readonly NotificationType InputRequestReceived = new("InputRequestReceived");

    /// <summary>Une contribution a été soumise (côté DataDoc / Coordinator) — BC-03.</summary>
    public static readonly NotificationType ContributionSubmitted = new("ContributionSubmitted");

    /// <summary>L'échéance d'une demande approche sans soumission — BC-03.</summary>
    public static readonly NotificationType RequestDeadlineApproaching = new("RequestDeadlineApproaching");

    /// <summary>Décision d'approbation : accordée — BC-05.</summary>
    public static readonly NotificationType ApprovalGranted = new("ApprovalGranted");

    /// <summary>Décision d'approbation : modifications demandées — BC-05.</summary>
    public static readonly NotificationType ChangesRequested = new("ChangesRequested");

    /// <summary>Décision d'approbation : rejetée — BC-05.</summary>
    public static readonly NotificationType ApprovalRejected = new("ApprovalRejected");

    private static readonly IReadOnlyDictionary<string, NotificationType> Known =
        new[]
        {
            InputRequestReceived, ContributionSubmitted, RequestDeadlineApproaching,
            ApprovalGranted, ChangesRequested, ApprovalRejected,
        }.ToDictionary(t => t.Code, StringComparer.Ordinal);

    /// <summary>
    /// Résout un type depuis son code canonique. Rejette tout code inconnu : seuls les événements
    /// internes de confiance sont notifiables (US-037, validation des entrées).
    /// </summary>
    public static NotificationType FromCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new NotificationValidationException("Le code de type de notification est obligatoire.");

        if (!Known.TryGetValue(code, out var type))
            throw new NotificationValidationException($"Type de notification non reconnu : '{code}'.");

        return type;
    }

    public override string ToString() => Code;
}

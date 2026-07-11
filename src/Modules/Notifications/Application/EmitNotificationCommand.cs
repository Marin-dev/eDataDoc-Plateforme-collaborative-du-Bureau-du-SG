using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Notifications.Application;

/// <summary>
/// Commande INTERNE d'émission d'une notification, appelée par les gestionnaires d'événements des
/// BC producteurs (BC-03 demande reçue / soumission / échéance, BC-05 décision). Elle n'est JAMAIS
/// exposée à un client : le contenu (type, réf. mission, cible) est produit par le système, pas par
/// une entrée utilisateur brute (US-037, validation des entrées).
///
/// Point d'intégration BC-03 (US-037) : BC-03 appelle <c>NotificationEmitter.EmitAsync</c> avec cette
/// commande depuis ses propres événements. BC-09 ne modifie pas BC-03 ; il expose ce contrat d'entrée.
/// </summary>
/// <param name="IdempotencyKey">Clé déterministe de l'événement source (exactly-once, anti-doublon au rejeu).</param>
/// <param name="TypeCode">Code canonique du type de notification (validé contre le catalogue fermé).</param>
/// <param name="MissionId">Mission de regroupement (RUX6).</param>
/// <param name="MissionLabel">Libellé de mission non sensible (métadonnée d'affichage).</param>
/// <param name="BoundedContext">BC émetteur (ex. "BC-03").</param>
/// <param name="OwnerDepartment">Department concernée (cloisonnement) ; null = portée mission.</param>
/// <param name="Confidentiality">Confidentialité de l'objet notifié (C3 → habilitation requise).</param>
/// <param name="RecipientProfileId">Destinataire personnel explicite ; null = audience de portée.</param>
/// <param name="OccurredAt">Instant métier fourni par un producteur interne de confiance ; sinon horloge serveur.</param>
public sealed record EmitNotificationCommand(
    string IdempotencyKey,
    string TypeCode,
    string MissionId,
    string? MissionLabel,
    string BoundedContext,
    Department? OwnerDepartment,
    ConfidentialityLevel Confidentiality,
    string? RecipientProfileId = null,
    DateTimeOffset? OccurredAt = null);

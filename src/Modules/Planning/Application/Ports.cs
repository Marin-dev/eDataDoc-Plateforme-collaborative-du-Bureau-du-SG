using EDataDoc.Modules.Planning.Domain;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>
/// Persistance des <see cref="Engagement"/> (référentiel BC-01). Adaptateur MVP = en mémoire ;
/// l'adaptateur EF Core (schéma <c>planning</c>) le remplacera sans toucher au domaine (port inchangé).
/// </summary>
public interface IEngagementStore
{
    void Save(Engagement engagement);
    bool TryGet(EngagementId id, out Engagement engagement);

    /// <summary>Tous les engagements (source non filtrée). Le filtrage de visibilité est appliqué EN AMONT
    /// du client par la couche application (US-010/013), jamais délégué au client.</summary>
    IReadOnlyList<Engagement> All();
}

/// <summary>
/// Fournisseur d'identité d'engagement (déterministe en test). Évite <c>Guid.NewGuid()</c> direct dans
/// le domaine pour garder les tests reproductibles.
/// </summary>
public interface IEngagementIdFactory
{
    string NewId();
}

/// <summary>
/// Entrée du journal d'audit BC-01 (US-010/011/012/023). Contenu minimal (R-NOT-01) : pas de donnée
/// sensible superflue, seulement l'identité de l'engagement et le fait journalisé.
/// </summary>
/// <param name="TimestampUtc">Horodatage serveur (SEC-REQ-17).</param>
/// <param name="ProfileId">Profil serveur ayant déclenché l'action.</param>
/// <param name="Event">Fait journalisé (ex. "EngagementDecisionRecorded", "MeetingAdded").</param>
/// <param name="EngagementId">Engagement concerné (identité seulement).</param>
/// <param name="Outcome">"Recorded" | "Permitted" | "Denied".</param>
/// <param name="Detail">Métadonnée courte non sensible (ex. "Approved", "SecurityEvent:UnauthorizedDecision").</param>
public sealed record PlanningAuditEntry(
    DateTimeOffset TimestampUtc,
    string ProfileId,
    string Event,
    string? EngagementId,
    string Outcome,
    string? Detail);

/// <summary>
/// PORT vers le journal d'audit append-only (BC-10, contrat TRANSVERSE possédé par une autre lane).
/// BC-01 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur append-only est fourni
/// par la lane BC-10 au moment de l'intégration. Ici, un double de test enregistre les entrées.
/// </summary>
public interface IPlanningAuditSink
{
    void Record(PlanningAuditEntry entry);
}

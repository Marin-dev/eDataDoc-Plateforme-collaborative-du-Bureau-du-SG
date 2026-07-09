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
/// Persistance des <see cref="ParticipationRequest"/> (référentiel BC-01, US-095 / ADR-036). Adaptateur MVP
/// = en mémoire ; l'adaptateur EF Core (schéma <c>planning</c>) le remplacera sans toucher au domaine.
/// <see cref="All"/> est la source NON filtrée : le cloisonnement Department (R-PRQ-04) est appliqué EN AMONT
/// du client par la couche application, jamais délégué au client.
/// </summary>
public interface IParticipationRequestStore
{
    void Save(ParticipationRequest request);
    bool TryGet(ParticipationRequestId id, out ParticipationRequest request);
    IReadOnlyList<ParticipationRequest> All();
}

/// <summary>
/// Fournisseur d'identité de demande de participation (déterministe en test — patron <see cref="IEngagementIdFactory"/>).
/// </summary>
public interface IParticipationRequestIdFactory
{
    string NewId();
}

/// <summary>
/// Persistance des réunions MISSION-ONLY (ADR-037, R-MTG-04) : réunions créées DIRECTEMENT sur une mission,
/// sans engagement porteur. Les réunions PRÉ-MISSION (engagement-only / deux-liens) restent portées par
/// l'agrégat <see cref="Engagement"/> ; seules les mission-only, qui n'ont pas d'agrégat racine engagement,
/// vivent ici (keyées par <see cref="MeetingId"/>). Adaptateur MVP = en mémoire.
/// </summary>
public interface IMeetingStore
{
    void Save(Meeting meeting);
    bool TryGet(MeetingId id, out Meeting meeting);
    bool Remove(MeetingId id);

    /// <summary>Toutes les réunions mission-only d'une mission donnée (source non filtrée : cloisonnement EN AMONT).</summary>
    IReadOnlyList<Meeting> ByMission(MeetingMissionId missionId);
}

/// <summary>
/// PORT vers BC-02 (Mission) : maintient la cohérence du <c>meetingCount</c> de l'espace mission quand
/// une réunion mission-only est ajoutée/retirée, ou qu'une réunion d'engagement est propagée à la mission
/// (R-MTG-03). BC-01 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur réel compose la
/// prise BC-01 → BC-02 au host. Un double de test l'implémente. No-op gracieux si la mission est inconnue
/// (une réunion peut viser une mission non provisionnée sans faire échouer sa création).
/// </summary>
public interface IMissionMeetingRefSink
{
    /// <summary>Enregistre (idempotent) la référence d'une réunion sur l'espace mission — union meetingCount.</summary>
    void Register(string missionId, string meetingId);

    /// <summary>Retire la référence d'une réunion de l'espace mission (suppression d'une réunion mission-only).</summary>
    void Unregister(string missionId, string meetingId);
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

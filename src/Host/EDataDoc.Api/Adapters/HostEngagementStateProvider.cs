using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace EDataDoc.Api.Adapters;

// ================================================================================================
//  CORRECTIF D'ALIGNEMENT T-006 — Prise inter-BC RÉELLE BC-01 (Planning) -> BC-02 (Mission).
//
//  POURQUOI : le front (missionApi.ts) appelait POST /api/v1/missions (provisioning US-020), mais le
//  seam SeamEngagementStateProvider renvoyait TOUJOURS null -> tout provisioning échouait (R-ENG-04),
//  l'écran mission ne pouvait pas se charger contre le vrai back. Cet adaptateur PROJETTE l'agrégat
//  Engagement (déjà testé, BC-01) vers le contexte de provisioning attendu par BC-02 — AUCUNE logique
//  métier (INVARIANT ADR-001) : lecture de l'état d'approbation (R-ENG-04), confidentialité héritée,
//  réunions rattachées. Même patron que HostContributionCatalog (BC-03 -> BC-04, ADR-016).
//
//  Borné NonProduction (barrière A-SIM) : en Production on conserve le seam fail-closed (prod bloquée
//  DEC-0077). Un engagement non approuvé -> ProvisioningAllowed=false -> BC-02 refuse (403 neutre).
// ================================================================================================
internal sealed class HostEngagementStateProvider : IEngagementStateProvider
{
    private readonly PlanningModule _planning;

    public HostEngagementStateProvider(PlanningModule planning) =>
        _planning = planning ?? throw new ArgumentNullException(nameof(planning));

    public EngagementProvisioningContext? GetProvisioningContext(string engagementId)
    {
        EngagementId id;
        try { id = EngagementId.Of(engagementId); }
        catch (PlanningValidationException) { return null; }

        var engagement = _planning.Engagements.All().FirstOrDefault(e => e.Id == id);
        if (engagement is null)
            return null;

        // Projection sans décision métier : l'approbation (R-ENG-04) et la confidentialité viennent de
        // l'agrégat BC-01 ; BC-02 applique ensuite ses propres gardes (rôle, throttle, 1:1).
        return new EngagementProvisioningContext(
            engagement.IsWorkspaceProvisioningAllowed,
            engagement.Confidentiality,
            engagement.Meetings.Select(m => m.Id.Value).ToList());
    }
}

// ================================================================================================
//  ADR-037 (T-MTG-01) — Prises inter-BC RÉELLES pour la Réunion à deux liens (Engagement ↔ Mission).
//
//  Deux adaptateurs symétriques, résolution PARESSEUSE des modules (rupture d'un éventuel cycle DI
//  BC-01 ↔ BC-02, même patron que HostMissionRequestLinkPort). AUCUNE logique métier (INVARIANT ADR-001) :
//  chaque adaptateur DÉLÈGUE à un service applicatif DÉJÀ TESTÉ.
// ================================================================================================

/// <summary>
/// BC-02 → BC-01 : PROPAGATION des réunions de l'engagement à la mission au provisioning (R-MTG-03). Appelé
/// par <c>MissionProvisioningService.Provision</c> dans l'opération de provisioning ; délègue au service testé
/// <c>MissionMeetingService.PropagateEngagementMeetingsToMission</c> (stampe le MissionId, journalise
/// MeetingLinkedToMission, garde le meetingCount cohérent). N'échoue jamais le provisioning (best-effort).
/// </summary>
internal sealed class HostMissionMeetingPropagation : IMissionMeetingPropagation
{
    private readonly IServiceProvider _services;

    public HostMissionMeetingPropagation(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public void PropagateEngagementMeetings(string engagementId, string missionId)
    {
        var planning = _services.GetRequiredService<PlanningModule>();
        planning.MissionMeetings.PropagateEngagementMeetingsToMission(engagementId, missionId);
    }
}

/// <summary>
/// BC-01 → BC-02 : maintien de la cohérence du <c>meetingCount</c> de l'espace mission (union héritées +
/// mission-only, R-MTG-03/04). Appelé par <c>MissionMeetingService</c> quand une réunion mission-only est
/// ajoutée/retirée ou qu'une réunion d'engagement est propagée ; délègue au service testé
/// <c>MissionWorkspaceService.SetMeetingRef</c>. No-op gracieux si la mission n'est pas provisionnée.
/// </summary>
internal sealed class HostMissionMeetingRefSink : EDataDoc.Modules.Planning.Application.IMissionMeetingRefSink
{
    private readonly IServiceProvider _services;

    public HostMissionMeetingRefSink(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public void Register(string missionId, string meetingId)
    {
        var mission = _services.GetRequiredService<EDataDoc.Modules.Mission.MissionModule>();
        mission.Workspace.SetMeetingRef(missionId, meetingId, present: true);
    }

    public void Unregister(string missionId, string meetingId)
    {
        var mission = _services.GetRequiredService<EDataDoc.Modules.Mission.MissionModule>();
        mission.Workspace.SetMeetingRef(missionId, meetingId, present: false);
    }
}

using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Domain;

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

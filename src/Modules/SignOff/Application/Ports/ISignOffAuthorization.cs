using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application.Ports;

/// <summary>
/// PORT vers la **garde d'accès serveur** (contrat transverse BC-08, US-003). BC-05 DÉPEND de ce
/// port (l'appelle à chaque frontière) mais NE l'implémente PAS : l'adaptateur réel — matrice
/// role × action + cloisonnement Department/mission + confidentialité C3 — est fourni par la lane
/// BC-08 (<c>AccessGuard</c>). Refus par défaut (SEC-REQ-05) ; la garde s'applique EN PLUS des
/// invariants de la machine à états.
///
/// Une implémentation par défaut basée sur les rôles (<see cref="Application.RoleBasedSignOffAuthorization"/>)
/// couvre les capacités de rôle du MVP et délègue le cloisonnement mission à un
/// <see cref="IMissionHabilitation"/> ; l'intégration finale la remplace par l'adaptateur BC-08.
/// </summary>
public interface ISignOffAuthorization
{
    /// <summary>Peut-il DEMANDER l'approbation d'une cible (US-050) ? (habilité sur la mission).</summary>
    bool CanRequestApproval(ActorContext actor, SignOffTarget target);

    /// <summary>Peut-il DÉCIDER l'étape courante (US-051) ? (rôle habilité au niveau/étape k).</summary>
    bool CanDecide(ActorContext actor, SignOffTarget target, SignOffStep currentStep);

    /// <summary>Peut-il CONFIGURER la profondeur du Sign-off (US-092) ? (Admin P07 uniquement).</summary>
    bool CanConfigureDepth(ActorContext actor);

    /// <summary>Peut-il TRANSMETTRE au SG (US-052) ? (habilité sur la mission ; la garde s'ajoute à R-SGN-01).</summary>
    bool CanTransmit(ActorContext actor, SignOffTarget target);
}

/// <summary>
/// PORT de cloisonnement mission : l'acteur est-il habilité sur la mission concernée (R-ACC-03) ?
/// Adaptateur réel = BC-08 (portée du profil / Department). Défaut permissif en test unitaire de rôle ;
/// un double restrictif exerce les scénarios « permission refusée sur mission non habilitée ».
/// </summary>
public interface IMissionHabilitation
{
    bool IsHabilitatedOnMission(ActorContext actor, string missionId);
}

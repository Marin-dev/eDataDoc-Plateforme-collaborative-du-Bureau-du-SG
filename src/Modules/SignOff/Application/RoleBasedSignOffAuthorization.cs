using EDataDoc.Modules.SignOff.Application.Ports;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>
/// Implémentation par défaut de <see cref="ISignOffAuthorization"/> fondée sur les **capacités de
/// rôle** du MVP (refus par défaut, SEC-REQ-05), déléguant le **cloisonnement mission** à un
/// <see cref="IMissionHabilitation"/>. Elle rend le module testable et exécutable de bout en bout
/// sans dépendance de compilation vers BC-08 ; à l'intégration, l'adaptateur BC-08 (<c>AccessGuard</c>)
/// la remplace pour une garde unifiée role × action + Department/mission + confidentialité C3.
///
/// Règles (alignées sur les personas des US) :
/// <list type="bullet">
///   <item>Demander l'approbation (US-050) : rôle <b>P03</b> (DSG/Advisor), habilité sur la mission.</item>
///   <item>Décider une étape (US-051) : rôle == rôle attendu de l'étape courante, habilité sur la mission.</item>
///   <item>Configurer la profondeur (US-092) : rôle <b>P07</b> (Admin) uniquement.</item>
///   <item>Transmettre au SG (US-052) : rôle <b>P03</b>, habilité sur la mission (la garde s'ajoute à R-SGN-01).</item>
/// </list>
/// </summary>
public sealed class RoleBasedSignOffAuthorization : ISignOffAuthorization
{
    /// <summary>Rôles autorisés à demander l'approbation / transmettre (DSG/Advisor).</summary>
    private static readonly HashSet<string> RequesterRoles = new(StringComparer.Ordinal) { "P03" };

    private const string AdminRole = "P07";

    private readonly IMissionHabilitation _missionHabilitation;

    public RoleBasedSignOffAuthorization(IMissionHabilitation? missionHabilitation = null)
        => _missionHabilitation = missionHabilitation ?? AllowAllMissions.Instance;

    public bool CanRequestApproval(ActorContext actor, SignOffTarget target)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(target);
        return RequesterRoles.Contains(actor.RoleCode)
            && _missionHabilitation.IsHabilitatedOnMission(actor, target.MissionId);
    }

    public bool CanDecide(ActorContext actor, SignOffTarget target, SignOffStep currentStep)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(currentStep);
        return string.Equals(actor.RoleCode, currentStep.RequiredApproverRole, StringComparison.Ordinal)
            && _missionHabilitation.IsHabilitatedOnMission(actor, target.MissionId);
    }

    public bool CanConfigureDepth(ActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return string.Equals(actor.RoleCode, AdminRole, StringComparison.Ordinal);
    }

    public bool CanTransmit(ActorContext actor, SignOffTarget target)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(target);
        return RequesterRoles.Contains(actor.RoleCode)
            && _missionHabilitation.IsHabilitatedOnMission(actor, target.MissionId);
    }

    /// <summary>Habilitation mission permissive par défaut (le cloisonnement réel vient de BC-08).</summary>
    private sealed class AllowAllMissions : IMissionHabilitation
    {
        public static readonly AllowAllMissions Instance = new();
        public bool IsHabilitatedOnMission(ActorContext actor, string missionId) => true;
    }
}

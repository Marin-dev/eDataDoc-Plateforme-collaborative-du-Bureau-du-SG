using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;
using KnowledgeArchiveId = EDataDoc.Modules.Knowledge.Domain.ArchiveId;
using KnowledgeMissionRef = EDataDoc.Modules.Knowledge.Domain.MissionRef;
using MissionRefDoc = EDataDoc.Modules.Documents.Domain.MissionRef;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// PRISES INTER-BC IN-PROCESS (ADR-012 §2 tableau, DEC-0046). Ces adaptateurs relient les ports d'une lane
/// au SERVICE RÉEL de la lane propriétaire, DANS LE PROCESSUS (monolithe modulaire, ADR-001/008). Ils ne
/// référencent les agrégats que PAR IDENTITÉ (context-map.md) : aucune FK inter-modules, aucun contenu
/// embarqué.
///
/// POSTURE DE SÉCURITÉ : refus par défaut (fail-closed). Là où la projection réelle du propriétaire n'est pas
/// encore exposée comme adaptateur prêt (ex. état de provisioning d'un Engagement, contexte d'archivage),
/// le host fournit un adaptateur CONSERVATEUR (refus/non-divulgation) plutôt qu'un double permissif. Ces
/// projections « riches » restent un INCRÉMENT documenté (voir note d'impl R-G5-04) et sont branchées ici
/// dès qu'elles existent, sans toucher aux domaines.
/// </summary>
internal static class CrossContextAdapterMarker
{
    // Fichier de regroupement documentaire ; les adaptateurs concrets suivent ci-dessous.
}

/// <summary>
/// Adaptateur du port BC-08 <see cref="EDataDoc.Modules.Mission.Application.IMissionAccessPolicy"/> et de
/// <see cref="EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy"/> : autorisation « sur la mission ».
/// Au MVP simulé, aucun binding profil ↔ mission n'existe côté BC-08 (BC-02 non intégré) : FAIL-CLOSED via
/// une allow-list explicite alimentée par la config/administration. Aligné sur la correction R-G5-06
/// (<c>ConfigurableMissionAuthorization</c>) : refus par défaut, autorisation UNIQUEMENT si habilité.
/// </summary>
public sealed class HostMissionAccessPolicy :
    EDataDoc.Modules.Mission.Application.IMissionAccessPolicy,
    EDataDoc.Modules.Knowledge.Application.IMissionAccessPolicy
{
    private readonly HashSet<string> _authorizedMissions;
    // NonProduction : sonde « la mission existe-t-elle réellement dans le référentiel BC-02 ? ». Permet de
    // DÉVERROUILLER les missions provisionnées par l'app (créées à l'exécution) SANS ouvrir aux missions
    // inexistantes/étrangères (celles-ci restent refusées — 403 neutre, cloisonnement préservé). Null hors
    // NonProduction ⇒ comportement strictement fail-closed (seule l'allow-list explicite compte, prod bloquée).
    private readonly Func<string, bool>? _isProvisioned;

    public HostMissionAccessPolicy(IEnumerable<string>? authorizedMissions = null, Func<string, bool>? isProvisioned = null)
    {
        _authorizedMissions = new HashSet<string>(authorizedMissions ?? Array.Empty<string>(), StringComparer.Ordinal);
        _isProvisioned = isProvisioned;
    }

    private bool IsAuthorized(string missionId) =>
        _authorizedMissions.Contains(missionId) || (_isProvisioned?.Invoke(missionId) ?? false);

    public bool IsAuthorizedOnMission(AccessProfile profile, EDataDoc.Modules.Mission.Domain.MissionId missionId)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(missionId);
        return IsAuthorized(missionId.Value);
    }

    public bool IsAuthorizedOnMission(AccessProfile profile, EDataDoc.Modules.Knowledge.Domain.MissionRef mission)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(mission);
        return IsAuthorized(mission.Value);
    }
}

/// <summary>
/// Adaptateur du port BC-02 <see cref="IDomainConfidentialityPolicy"/> vers la SOURCE DE VÉRITÉ réelle du
/// cloisonnement C3 : l'ACL <see cref="IConfidentialityPolicyStore"/> possédée par BC-08 (SEC-REQ-32).
/// Mappe le <see cref="LogisticsDomain"/> vers le <see cref="Department"/> correspondant. Refus par défaut :
/// une entrée C3 non explicitement habilitée est refusée.
/// </summary>
public sealed class HostDomainConfidentialityPolicy : IDomainConfidentialityPolicy
{
    private readonly IConfidentialityPolicyStore _confidentiality;

    public HostDomainConfidentialityPolicy(IConfidentialityPolicyStore confidentiality) =>
        _confidentiality = confidentiality ?? throw new ArgumentNullException(nameof(confidentiality));

    public bool IsEntitled(Role role, LogisticsDomain domain, ConfidentialityLevel level)
    {
        // C0/C1/C2 non gouvernés par l'ACL C3 : la garde Department/Matrice s'applique en amont.
        if (level != ConfidentialityLevel.HighlyConfidential)
            return true;

        var department = Department.Of(domain switch
        {
            LogisticsDomain.HR => "HR",
            LogisticsDomain.Finance => "Finance",
            LogisticsDomain.Protocol => "Protocol",
            _ => "_global",
        });

        return _confidentiality.IsEntitled(role, department, ConfidentialityLevel.HighlyConfidential);
    }
}

/// <summary>
/// Adaptateur NonProduction du port BC-02 <see cref="IMissionArchivalContextProvider"/> (US-073). La
/// projection réelle du cycle de vie mission (BC-02) n'étant pas encore intégrée, le host fournit un contexte
/// d'archivabilité pour une allow-list EXPLICITE de missions de démonstration (traitées <c>Executed</c>).
/// Toute mission hors allow-list retourne <c>null</c> (non-divulgation, archivage refusé par défaut —
/// posture identique à <see cref="SeamMissionArchivalContextProvider"/>). Allow-list vide ⇒ comportement
/// fail-closed strictement équivalent au seam (utilisé hors NonProduction).
/// </summary>
public sealed class HostMissionArchivalContextProvider : IMissionArchivalContextProvider
{
    private readonly HashSet<string> _executedMissions;
    private readonly ConfidentialityLevel _confidentiality;

    public HostMissionArchivalContextProvider(
        IEnumerable<string>? executedMissions = null,
        ConfidentialityLevel confidentiality = ConfidentialityLevel.PublicInternal)
    {
        _executedMissions = new HashSet<string>(executedMissions ?? Array.Empty<string>(), StringComparer.Ordinal);
        _confidentiality = confidentiality;
    }

    public MissionArchivalContext? GetArchivalContext(KnowledgeMissionRef mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        return _executedMissions.Contains(mission.Value)
            ? new MissionArchivalContext(IsExecuted: true, _confidentiality, Array.Empty<string>())
            : null;
    }
}

/// <summary>
/// Adaptateur NonProduction du port BC-01/BC-02 <see cref="ICalendarLinkRedirector"/> (US-073). L'effet réel
/// (redirection du lien calendaire vers l'archive) est possédé par la lane calendrier/mission ; en démo
/// NonProduction il est acté (retourne <c>true</c>) UNIQUEMENT pour une allow-list explicite de missions,
/// afin que l'archivage aboutisse de bout en bout. Hors allow-list ⇒ <c>false</c> (état Erreur explicite,
/// posture identique à <see cref="SeamCalendarLinkRedirector"/>). Allow-list vide ⇒ équivalent au seam.
/// </summary>
public sealed class HostCalendarLinkRedirector : ICalendarLinkRedirector
{
    private readonly HashSet<string> _redirectableMissions;

    public HostCalendarLinkRedirector(IEnumerable<string>? redirectableMissions = null) =>
        _redirectableMissions = new HashSet<string>(redirectableMissions ?? Array.Empty<string>(), StringComparer.Ordinal);

    public bool RedirectToArchive(KnowledgeMissionRef mission, KnowledgeArchiveId archive)
    {
        ArgumentNullException.ThrowIfNull(mission);
        return _redirectableMissions.Contains(mission.Value);
    }
}

/// <summary>
/// Adaptateur NonProduction du port BC-08 <see cref="IKnowledgeAccessPolicy"/> (cloisonnement du Knowledge
/// Centre — US-081/082, R-SRC-02). Remplace le <c>SeamKnowledgeAccessPolicy</c> (qui refuse tout &gt; C0/C1) par
/// un cloisonnement RÉEL fondé sur les primitives BC-08 déjà amorcées — SANS logique métier propre (ADR-001) :
/// <list type="bullet">
///   <item><b>Portée (moindre privilège, R-ACC-06)</b> : une entrée cloisonnée à une Department n'est visible
///     que si le <see cref="PermissionScope"/> du profil couvre cette Department.</item>
///   <item><b>C0/C1 (Public/Internal)</b> : réutilisable org-wide (sous réserve de la portée ci-dessus).</item>
///   <item><b>C2 (Confidential)</b> : la portée Department fait office d'habilitation ; un contenu C2 transverse
///     (sans Department) exige une portée transverse (AllDepartments).</item>
///   <item><b>C3 (Highly confidential)</b> : délègue à la SOURCE DE VÉRITÉ réelle du cloisonnement C3, l'ACL BC-08
///     <see cref="IConfidentialityPolicyStore"/> (SEC-REQ-32) — identique à <see cref="HostDomainConfidentialityPolicy"/>.
///     Un C3 non départementé est refusé (fail-closed).</item>
/// </list>
/// Refus par défaut. En Production le <c>SeamKnowledgeAccessPolicy</c> (fail-closed) reste en place (prod bloquée, DEC-0077).
/// </summary>
public sealed class HostKnowledgeAccessPolicy : IKnowledgeAccessPolicy
{
    private readonly IConfidentialityPolicyStore _confidentiality;

    public HostKnowledgeAccessPolicy(IConfidentialityPolicyStore confidentiality) =>
        _confidentiality = confidentiality ?? throw new ArgumentNullException(nameof(confidentiality));

    public bool CanAccess(AccessProfile profile, Department? department, ConfidentialityLevel level)
    {
        ArgumentNullException.ThrowIfNull(profile);

        // Moindre privilège (R-ACC-06) : une entrée cloisonnée exige que la portée couvre la Department.
        if (department is not null && !profile.Scope.Covers(department))
            return false;

        return level switch
        {
            ConfidentialityLevel.PublicInternal => true,                                   // C0/C1 org-wide (portée déjà vérifiée)
            ConfidentialityLevel.Confidential => department is not null || profile.Scope.AllDepartments, // C2 : portée = habilitation
            ConfidentialityLevel.HighlyConfidential => department is not null
                && _confidentiality.IsEntitled(profile.Role, department, ConfidentialityLevel.HighlyConfidential), // C3 : ACL source de vérité
            _ => false,
        };
    }
}

/// <summary>
/// Adaptateur NonProduction du port BC-02 <see cref="IReuseTargetGateway"/> (réemploi de contenu, US-082).
/// La projection réelle de l'éditabilité d'une <c>MissionWorkspace</c> (BC-02) n'étant pas intégrée, le host
/// autorise le rattachement pour une allow-list EXPLICITE de missions cibles de démonstration (traitées comme
/// éditables). Toute mission hors allow-list retourne <c>false</c> (fail-closed, refus par défaut — posture
/// identique à <see cref="SeamReuseTargetGateway"/>). Allow-list vide ⇒ strictement équivalent au seam
/// (utilisé hors NonProduction, prod bloquée DEC-0077). Le rôle (P03) est vérifié EN AMONT par le service.
/// </summary>
public sealed class HostReuseTargetGateway : IReuseTargetGateway
{
    private readonly HashSet<string> _editableMissions;

    public HostReuseTargetGateway(IEnumerable<string>? editableMissions = null) =>
        _editableMissions = new HashSet<string>(editableMissions ?? Array.Empty<string>(), StringComparer.Ordinal);

    public bool IsEditableTarget(AccessProfile profile, KnowledgeMissionRef targetMission)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(targetMission);
        return _editableMissions.Contains(targetMission.Value);
    }

    // Sélecteur de mission cible (F5) : renvoie EXACTEMENT l'allow-list éditable (même source que
    // IsEditableTarget) — toute option proposée est donc acceptée par la réutilisation. Le rôle (P03) a déjà
    // été vérifié en amont par le service. En l'absence de projection BC-02 réelle, le libellé = l'identité.
    public IReadOnlyList<EditableMissionTarget> ListEditableTargets(AccessProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return _editableMissions
            .OrderBy(id => id, StringComparer.Ordinal)
            .Select(id => new EditableMissionTarget(id, id))
            .ToList();
    }

    // Rattachement d'origine (traçabilité) : aboutit pour une cible éditable de démo. En l'absence de la
    // projection BC-02 réelle, aucun effet embarqué au-delà du signalement (le compteur K8 est porté par BC-06).
    public bool AttachReusedContent(KnowledgeMissionRef targetMission, EDataDoc.Modules.Knowledge.Domain.EntryId source)
    {
        ArgumentNullException.ThrowIfNull(targetMission);
        ArgumentNullException.ThrowIfNull(source);
        return _editableMissions.Contains(targetMission.Value);
    }
}

/// <summary>
/// Adaptateur du port BC-04 <see cref="EDataDoc.Modules.Documents.Application.IMissionAuthorization"/> :
/// réutilise la correction fail-closed R-G5-06 (allow-list explicite). Refus par défaut.
/// </summary>
public sealed class HostDocumentsMissionAuthorization : EDataDoc.Modules.Documents.Application.IMissionAuthorization
{
    private readonly HashSet<string> _authorizedMissions;
    // Voir HostMissionAccessPolicy : sonde NonProduction « mission provisionnée dans BC-02 ». Déverrouille la
    // production documentaire (assemblage/sign-off) pour toute mission RÉELLEMENT créée par l'app, sans exposer
    // les missions inexistantes (refus par défaut préservé). Null hors NonProduction ⇒ fail-closed strict.
    private readonly Func<string, bool>? _isProvisioned;

    public HostDocumentsMissionAuthorization(IEnumerable<string>? authorizedMissions = null, Func<string, bool>? isProvisioned = null)
    {
        _authorizedMissions = new HashSet<string>(authorizedMissions ?? Array.Empty<string>(), StringComparer.Ordinal);
        _isProvisioned = isProvisioned;
    }

    public bool IsAuthorizedOnMission(AccessProfile profile, MissionRefDoc mission)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(mission);
        return _authorizedMissions.Contains(mission.Value) || (_isProvisioned?.Invoke(mission.Value) ?? false);
    }
}

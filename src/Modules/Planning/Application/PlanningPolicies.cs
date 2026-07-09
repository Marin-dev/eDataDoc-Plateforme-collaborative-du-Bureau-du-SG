using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>
/// Politique de VISIBILITÉ du calendrier (US-010/013, R-ENG-03 / R-ACC-01).
///
/// L'agenda du Secrétaire Général a un cloisonnement propre à BC-01 : les engagements
/// « interne/confidentiel » (C2/C3) ne sont visibles QUE du GROUPE RESTREINT. Cette politique est
/// la SOURCE DE VÉRITÉ de ce cloisonnement calendaire côté serveur ; elle ne dépend jamais d'un
/// paramètre fourni par le client (R-ACC-02).
///
/// RÉCONCILIATION (DEC-0074) : le point de vérité unique est la matrice BC-08, qui accorde
/// <c>ViewCalendarConfidential</c> à {P01, P02, P03}. La lecture initiale « P02 seul » des US-010/US-013
/// était trop restrictive : P01 (SGL, titulaire de l'agenda) et P03 (DSG, orchestrateur) ont un besoin
/// légitime de l'agenda confidentiel. Le défaut BC-01 est donc aligné sur {P01, P02, P03}. Le groupe
/// reste configurable pour un cloisonnement plus fin par mission sans changer le code.
/// </summary>
public sealed class CalendarVisibilityPolicy
{
    private readonly IReadOnlySet<Role> _restrictedGroup;

    public CalendarVisibilityPolicy(IReadOnlySet<Role>? restrictedGroup = null)
        => _restrictedGroup = restrictedGroup ?? new HashSet<Role> { Role.P01_SGL, Role.P02_SGM, Role.P03_DSG };

    /// <summary>Le rôle appartient-il au groupe restreint autorisé à voir l'agenda interne/confidentiel ?</summary>
    public bool IsInRestrictedGroup(Role role) => _restrictedGroup.Contains(role);

    /// <summary>
    /// Un engagement est-il visible par ce profil ? Public (C0/C1) → tout profil authentifié ;
    /// interne/confidentiel (C2/C3) → groupe restreint uniquement.
    /// </summary>
    public bool CanSee(Role role, ConfidentialityLevel confidentiality)
        => confidentiality < ConfidentialityLevel.Confidential || IsInRestrictedGroup(role);
}

/// <summary>
/// Politique d'autorisation des COMMANDES BC-01 (écritures : enregistrer une invitation, décider,
/// gérer les réunions). Refus par défaut, décision SERVEUR (l'auth simulée US-001 ne fournit qu'un
/// rôle revendiqué).
///
/// INTÉGRATION (BC-08) — DEC-0072 : ces commandes d'écriture ont été PROMUES dans l'ensemble fermé
/// <c>AccessAction</c> (contrat possédé par BC-08). Cette politique DÉLÈGUE désormais la capacité
/// role × action à la <see cref="AuthorizationMatrix"/> (point de vérité unique) au lieu de dupliquer
/// les rôles en dur : plus de dérive entre la matrice partagée et la politique locale. Le cloisonnement
/// calendaire (C2/C3) reste appliqué par <see cref="CalendarVisibilityPolicy"/>.
/// </summary>
public static class EngagementCommandPolicy
{
    private static readonly AuthorizationMatrix Matrix = AuthorizationMatrix.Default();

    /// <summary>US-011 : seul le Support/Coordinator (P05) enregistre une invitation.</summary>
    public static bool CanRegisterInvitation(Role role) => Matrix.IsPermitted(role, AccessAction.RegisterInvitation);

    /// <summary>US-012 : seul le Bureau du SG habilité (P02) décide (Approve/Decline). SEC-REQ-05.</summary>
    public static bool CanDecideEngagement(Role role) => Matrix.IsPermitted(role, AccessAction.DecideEngagement);

    /// <summary>US-023 : l'orchestrateur (P03) et le Support (P05) gèrent les réunions d'une mission.</summary>
    public static bool CanManageMeetings(Role role) => Matrix.IsPermitted(role, AccessAction.ManageMeetings);
}

/// <summary>
/// Politique d'autorisation de la surface ENTRANTE Request Calendar (US-095 / ADR-036), miroir de
/// <see cref="EngagementCommandPolicy"/> : DÉLÈGUE la capacité role × action à la <see cref="AuthorizationMatrix"/>
/// (point de vérité unique DEC-0072). Le cloisonnement Department (R-PRQ-04) est appliqué EN PLUS par
/// <c>PermissionScope.Covers</c> côté service, jamais à la place et jamais depuis un paramètre client.
/// </summary>
public static class ParticipationRequestPolicy
{
    private static readonly AuthorizationMatrix Matrix = AuthorizationMatrix.Default();

    /// <summary>US-095 : une Direction (P04/P06) SOUMET une demande de participation. SEC-REQ-05.</summary>
    public static bool CanSubmit(Role role) => Matrix.IsPermitted(role, AccessAction.SubmitParticipationRequest);

    /// <summary>US-095 : le Bureau du SG habilité (P02, ou P05 délégué) DÉCIDE (Approve/Decline). SEC-REQ-05.</summary>
    public static bool CanDecide(Role role) => Matrix.IsPermitted(role, AccessAction.DecideParticipationRequest);
}

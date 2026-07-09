using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Application;

/// <summary>
/// Règle d'accès d'une ROUTE de navigation (préfixe stable). US-008 / ADR-031 / ADR-032.
/// Une route est visible pour un rôle si elle est <see cref="Public"/>, OU si le rôle figure
/// explicitement dans <see cref="Roles"/> (fallback MVP pour les routes sans AccessAction dédiée),
/// OU si la matrice permet AU MOINS une des <see cref="AnyOf"/> (dérivation de l'autorisation serveur).
/// </summary>
public sealed record RouteAccessRule(
    string RouteKey,
    IReadOnlySet<AccessAction> AnyOf,
    IReadOnlySet<Role> Roles,
    bool Public);

/// <summary>
/// Table d'accès rôle → route (US-008 / ADR-031). PROJECTION faisant autorité de l'autorisation serveur
/// (<see cref="AuthorizationMatrix"/>, BC-08) : elle N'INVENTE aucun droit, elle exprime pour chaque route
/// protégée la capacité minimale requise. C'est la source de vérité de la visibilité de nav ; le miroir
/// front (<c>src/web/src/app/routeAccess.ts</c>) est verrouillé contre elle par un test de concordance
/// (ADR-032). Elle NE REMPLACE PAS la garde serveur (<see cref="AccessGuard"/>) : un accès direct à une
/// route masquée reste refusé côté API (403 neutre, journalisé — défense en profondeur, US-003/US-004).
///
/// Dette assumée (§1.5 des contrats partagés) : <c>/audit</c> et <c>/knowledge-centre</c> n'ont pas encore
/// d'AccessAction dédiée ; ils sont exprimés en <see cref="RouteAccessRule.Roles"/> explicite (aligné sur
/// <c>HostAuditReadAuthorization</c> P07 et la politique Knowledge P03/P05). À dériver de la matrice post-MVP.
/// </summary>
public sealed class RouteAccessMap
{
    private readonly AuthorizationMatrix _matrix;
    private readonly IReadOnlyList<RouteAccessRule> _rules;

    private RouteAccessMap(AuthorizationMatrix matrix, IReadOnlyList<RouteAccessRule> rules)
    {
        _matrix = matrix;
        _rules = rules;
    }

    /// <summary>Vue lisible des règles (diagnostic / tests de concordance).</summary>
    public IReadOnlyList<RouteAccessRule> Rules => _rules;

    /// <summary>
    /// Table faisant autorité du MVP (contrats-techniques-partages §1.3), dérivée de la matrice fournie.
    /// L'ordre de déclaration est stable (utilisé par <see cref="AllowedRoutes"/>).
    /// </summary>
    public static RouteAccessMap Default(AuthorizationMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        static IReadOnlySet<AccessAction> Actions(params AccessAction[] a) => new HashSet<AccessAction>(a);
        static IReadOnlySet<Role> RoleSet(params Role[] r) => new HashSet<Role>(r);
        var noAction = Actions();
        var noRole = RoleSet();

        RouteAccessRule Public(string routeKey) => new(routeKey, noAction, noRole, Public: true);
        RouteAccessRule Cap(string routeKey, params AccessAction[] anyOf) => new(routeKey, Actions(anyOf), noRole, Public: false);
        RouteAccessRule RolesOnly(string routeKey, params Role[] roles) => new(routeKey, noAction, RoleSet(roles), Public: false);

        var rules = new List<RouteAccessRule>
        {
            Public("/"),
            Cap("/calendrier", AccessAction.ViewCalendarPublic),
            Cap("/recherche", AccessAction.Search),
            Cap("/invitations", AccessAction.DecideEngagement, AccessAction.RegisterInvitation, AccessAction.ManageMeetings),
            // US-095 — Request Calendar : la Direction (Submit) ET le décideur (Decide) voient l'entrée.
            Cap("/request-calendar", AccessAction.SubmitParticipationRequest, AccessAction.DecideParticipationRequest),
            Cap("/request-centre", AccessAction.SubmitContribution),
            Cap("/suivi-demandes", AccessAction.CreateInputRequest, AccessAction.CancelRequest, AccessAction.ReturnForRevision),
            RolesOnly("/knowledge-centre", Role.P03_DSG, Role.P05_Support),
            // US-055 — inbox « Mes approbations » (sign-offs en attente de la décision de l'approbateur).
            // Réservé à l'approbateur P02 (SGM) : au MVP la profondeur par défaut est mono-étape SGM (P02)
            // et l'US scope explicitement l'entrée à P02 (un non-approbateur ne voit PAS l'entrée, R5). Il
            // n'existe pas encore d'AccessAction « décider un sign-off » dans la matrice ; exprimé en
            // roles{P02} explicite (dette assumée §1.5, à dériver post-MVP). Le serveur reste l'autorité :
            // l'endpoint /signoffs/pending recalcule l'éligibilité (CanDecide) et renvoie [] à tout autre rôle.
            RolesOnly("/mes-approbations", Role.P02_SGM),
            Cap("/m/missions", AccessAction.ReadDocument),
            RolesOnly("/audit", Role.P07_Admin),
            Cap("/administration", AccessAction.AdministerAccess),
            Public("/notifications"),
        };

        return new RouteAccessMap(matrix, rules);
    }

    /// <summary>
    /// Vrai si la route est ouverte au profil. Une route NON déclarée (route profonde, ex. « /missions/{id} »)
    /// est autorisée par défaut ici — sa vraie protection est la garde serveur de l'API qu'elle appelle.
    /// </summary>
    public bool IsAllowed(AccessProfile profile, string routeKey)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var rule = _rules.FirstOrDefault(r => r.RouteKey == routeKey);
        return rule is null || AllowsRole(rule, profile.Role);
    }

    /// <summary>Liste (ordre stable) des routeKeys déclarés visibles pour le profil résolu serveur.</summary>
    public IReadOnlyList<string> AllowedRoutes(AccessProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return _rules.Where(r => AllowsRole(r, profile.Role)).Select(r => r.RouteKey).ToList();
    }

    private bool AllowsRole(RouteAccessRule rule, Role role) =>
        rule.Public
        || rule.Roles.Contains(role)
        || rule.AnyOf.Any(a => _matrix.IsPermitted(role, a));
}

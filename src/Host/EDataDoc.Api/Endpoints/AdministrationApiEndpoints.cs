using Edatadoc.Access;
using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'INTÉGRATION G5/F6 — Surface HTTP de l'Administration des accès (BC-08 + BC-05 config).
//
//  POURQUOI : les services applicatifs d'administration étaient testés (verts — US-090/091/092/093)
//  mais SANS surface HTTP ; le front (adminApi.ts, écran /administration) appelait /api/v1/* qui
//  n'existaient pas (R-G5-07). Ces endpoints EXPOSENT les services DÉJÀ TESTÉS au front — ILS
//  N'AJOUTENT AUCUNE LOGIQUE MÉTIER (INVARIANT ADR-001). Chaque endpoint : (1) résout le profil simulé
//  courant (cookie x-sim-profile, identité NonProduction), (2) exerce la garde d'accès BC-08 TESTÉE
//  pour cloisonner l'administration à P07 (refus 403 NEUTRE — R-ACC-06, jamais un simple masquage
//  d'UI), (3) délègue au service applicatif, (4) traduit le résultat en statut HTTP.
//
//  Cloisonnement (R5) : les LECTURES admin (profils, ACL, config Sign-off) sont pré-gardées ici avec
//  AccessGuard (AdministerAccess / ConfigureConfidentiality) pour NE RIEN divulguer à un non-P07 — la
//  réutilisation de la garde testée n'est pas de la logique métier, c'est l'application du contrat
//  transverse BC-08. Les MUTATIONS restent en plus gardées par les services eux-mêmes (défense en
//  profondeur). Bornée NonProduction (barrière A-SIM) : enregistrée dans Program.cs seulement hors prod.
//
//  Contrat aligné sur adminApi.ts : camelCase (JsonSerializerDefaults.Web) + enums en chaîne
//  (JsonStringEnumConverter, Program.cs) → Role / ConfidentialityLevel lisibles (« P07_Admin », « HighlyConfidential »).
// ================================================================================================

/// <summary>Vue à plat d'un AccessProfile (US-090). Miroir de <c>AccessProfileView</c> (front).</summary>
internal sealed record AccessProfileDto(string ProfileId, string Role, bool AllDepartments, IReadOnlyList<string> Departments);

/// <summary>Vue d'une habilitation de confidentialité (US-091). Miroir de <c>ConfidentialityEntitlementView</c>.</summary>
internal sealed record ConfidentialityEntitlementDto(string Role, string Department, string Level);

/// <summary>Données de référence pour les listes de l'écran admin (rôles / departments / niveaux).</summary>
internal sealed record AccessReferenceDto(IReadOnlyList<string> Roles, IReadOnlyList<string> Departments, IReadOnlyList<string> Levels);

/// <summary>Corps de création/mise à jour d'un profil (US-090). Le périmètre est explicite (moindre privilège).</summary>
internal sealed record UpsertProfileBody(string? ProfileId, string? Role, bool AllDepartments, IReadOnlyList<string>? Departments);

/// <summary>Corps d'habilitation de confidentialité (US-091).</summary>
internal sealed record GrantConfidentialityBody(string? Role, string? Department, string? Level);

/// <summary>Vue de la profondeur effective d'une portée de Sign-off (US-092).</summary>
internal sealed record SignOffDepthDto(string ScopeKey, int Depth, IReadOnlyList<string> Steps);

/// <summary>Corps de configuration de la profondeur (US-092) : preset OU rôles ordonnés explicites.</summary>
internal sealed record ConfigureDepthBody(string? ScopeKey, string? Preset, IReadOnlyList<string>? ApproverRolesInOrder);

/// <summary>Statut du garde-fou du mode simulé (US-093) : autorisé / message / environnement résolu.</summary>
internal sealed record SimulatedModeStatusDto(bool Allowed, string Message, bool EnvironmentUnavailable, string Environment);

/// <summary>Mappe les routes HTTP de l'administration des accès (F6) sur les services applicatifs testés.</summary>
public static class AdministrationApiEndpoints
{
    public static IEndpointRouteBuilder MapAdministrationApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // ==========================================================================================
        //  US-090 — Gérer les profils et rôles (least privilege). Réservé P07 (AdministerAccess).
        // ==========================================================================================

        // Liste des profils (sert Chargement / Vide / matrice Role x Périmètre). Gardé P07 (non-divulgation).
        v1.MapGet("/access/profiles", (HttpContext ctx, AccessModule access, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            if (!IsAdmin(access, caller, AccessAction.AdministerAccess))
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            var view = access.Administration.ListProfiles()
                .OrderBy(p => p.ProfileId, StringComparer.Ordinal)
                .Select(ToDto)
                .ToList();
            return Results.Ok(view);
        });

        // Création / mise à jour d'un profil (US-090). La garde + la validation d'intégrité vivent dans le service.
        v1.MapPost("/access/profiles", (UpsertProfileBody body, HttpContext ctx, AccessModule access, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            // Pré-garde NEUTRE (403 sans message) pour ne pas révéler l'API d'admin à un non-P07 ; le service re-vérifie.
            if (!IsAdmin(access, caller, AccessAction.AdministerAccess))
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            var scope = BuildScope(body.AllDepartments, body.Departments);
            var result = access.Administration.UpsertProfile(caller, body.ProfileId ?? string.Empty, body.Role ?? string.Empty, scope);
            return result.Success
                ? Results.Ok(new { message = result.Message })
                : Results.Json(new { message = result.Message }, statusCode: StatusCodes.Status422UnprocessableEntity);
        });

        // ==========================================================================================
        //  US-091 — Configurer cloisonnement & confidentialité. Réservé P07 (ConfigureConfidentiality).
        // ==========================================================================================

        // Habilitations de confidentialité existantes (ACL applicative — source de vérité, SEC-REQ-32).
        v1.MapGet("/access/confidentiality", (HttpContext ctx, AccessModule access, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            if (!IsAdmin(access, caller, AccessAction.ConfigureConfidentiality))
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            var view = access.Confidentiality.All()
                .Select(e => new ConfidentialityEntitlementDto(e.Role.ToString(), e.Department.Code, e.Level.ToString()))
                .OrderBy(e => e.Department, StringComparer.Ordinal)
                .ThenBy(e => e.Role, StringComparer.Ordinal)
                .ToList();
            return Results.Ok(view);
        });

        // Ajout d'une habilitation (Role, Department, Level) → ACL. Department inexistante → 422 (service).
        v1.MapPost("/access/confidentiality", (GrantConfidentialityBody body, HttpContext ctx, AccessModule access, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            if (!IsAdmin(access, caller, AccessAction.ConfigureConfidentiality))
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            if (!Enum.TryParse<Role>(body.Role, ignoreCase: false, out var role))
                return Results.Json(new { message = $"Rôle invalide : '{body.Role}'." }, statusCode: StatusCodes.Status422UnprocessableEntity);
            if (!Enum.TryParse<ConfidentialityLevel>(body.Level, ignoreCase: false, out var level))
                return Results.Json(new { message = $"Niveau de confidentialité invalide : '{body.Level}'." }, statusCode: StatusCodes.Status422UnprocessableEntity);
            if (string.IsNullOrWhiteSpace(body.Department))
                return Results.Json(new { message = "Department requise." }, statusCode: StatusCodes.Status422UnprocessableEntity);

            var result = access.Administration.GrantConfidentiality(caller, role, Department.Of(body.Department), level);
            return result.Success
                ? Results.Ok(new { message = result.Message })
                : Results.Json(new { message = result.Message }, statusCode: StatusCodes.Status422UnprocessableEntity);
        });

        // Données de référence (rôles / departments / niveaux) pour les listes déroulantes de l'écran. Gardé P07.
        v1.MapGet("/access/reference", (HttpContext ctx, AccessModule access, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            if (!IsAdmin(access, caller, AccessAction.AdministerAccess))
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            // Departments connues = union des portées de profils bornés + des habilitations existantes
            // (projection en lecture des référentiels testés — aucune logique métier ajoutée).
            var departments = access.Administration.ListProfiles()
                .Where(p => !p.Scope.AllDepartments)
                .SelectMany(p => p.Scope.Departments.Select(d => d.Code))
                .Concat(access.Confidentiality.All().Select(e => e.Department.Code))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToList();

            return Results.Ok(new AccessReferenceDto(
                Roles: Enum.GetNames<Role>(),
                Departments: departments,
                Levels: Enum.GetNames<ConfidentialityLevel>()));
        });

        // ==========================================================================================
        //  US-092 — Configurer la profondeur du Sign-off (1..N, défaut mono-étape). Réservé P07.
        // ==========================================================================================

        // Profondeur EFFECTIVE d'une portée (défaut mono-étape si non réglée — jamais vide). Gardé P07.
        v1.MapGet("/signoff-config", async (string? scopeKey, HttpContext ctx, AccessModule access, SignOffModule signoff, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            if (!IsAdmin(access, caller, AccessAction.AdministerAccess))
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            if (string.IsNullOrWhiteSpace(scopeKey))
                return Results.Json(new { message = "La portée (scopeKey) est obligatoire." }, statusCode: StatusCodes.Status422UnprocessableEntity);

            try
            {
                var config = await signoff.Configuration.GetEffectiveAsync(scopeKey);
                return Results.Ok(ToDto(config));
            }
            catch (SignOffValidationException ex)
            {
                return Results.Json(new { message = ex.Message }, statusCode: StatusCodes.Status422UnprocessableEntity);
            }
        });

        // Configuration de la profondeur (US-092). Preset OU rôles ordonnés. 0 étape interdit (422 via domaine).
        v1.MapPost("/signoff-config", async (ConfigureDepthBody body, HttpContext ctx, AccessModule access, SignOffModule signoff, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            if (!IsAdmin(access, caller, AccessAction.AdministerAccess))
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            if (string.IsNullOrWhiteSpace(body.ScopeKey))
                return Results.Json(new { message = "La portée (scopeKey) est obligatoire." }, statusCode: StatusCodes.Status422UnprocessableEntity);

            SignOffDepthPreset? preset = null;
            if (!string.IsNullOrWhiteSpace(body.Preset))
            {
                if (!Enum.TryParse<SignOffDepthPreset>(body.Preset, ignoreCase: false, out var parsed))
                    return Results.Json(new { message = $"Preset inconnu : '{body.Preset}'." }, statusCode: StatusCodes.Status422UnprocessableEntity);
                preset = parsed;
            }

            var command = new ConfigureDepthCommand
            {
                Actor = ToActor(caller),
                ScopeKey = body.ScopeKey,
                Preset = preset,
                ApproverRolesInOrder = body.ApproverRolesInOrder,
            };

            try
            {
                var result = await signoff.Configuration.ConfigureAsync(command);
                return Results.Ok(new SignOffDepthDto(result.ScopeKey, result.NewDepth, result.Steps));
            }
            catch (SignOffAuthorizationException)
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden); // non-divulgation neutre
            }
            catch (SignOffValidationException ex)
            {
                return Results.Json(new { message = ex.Message }, statusCode: StatusCodes.Status422UnprocessableEntity);
            }
        });

        // ==========================================================================================
        //  US-093 — Garde-fou du mode simulé (fail-closed). Statut consommé par la bannière/panneau UI.
        // ==========================================================================================

        // Statut d'évaluation du garde-fou pour l'opérateur courant + environnement résolu (observabilité).
        // Non sensible (aucune donnée d'accès) : accessible à tout profil résolu, alimente la garde visible.
        v1.MapGet("/system/simulated-mode-status", (HttpContext ctx, AccessModule access, ISystemEnvironment environment, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var evaluation = access.ModeGuard.Evaluate(caller.ProfileId);
            var environmentKind = ResolveEnvironmentSafely(environment);
            return Results.Ok(new SimulatedModeStatusDto(
                Allowed: evaluation.Allowed,
                Message: evaluation.Message,
                EnvironmentUnavailable: evaluation.EnvironmentUnavailable,
                Environment: environmentKind));
        });

        return app;
    }

    // --- Helpers de projection / mapping (aucune décision métier — pure traduction). ------------------

    private static bool IsAdmin(AccessModule access, AccessProfile caller, AccessAction action) =>
        access.Guard.Authorize(caller, action, resource: null).IsPermitted;

    private static AccessProfileDto ToDto(AccessProfile p) => new(
        p.ProfileId,
        p.Role.ToString(),
        p.Scope.AllDepartments,
        p.Scope.AllDepartments ? Array.Empty<string>() : p.Scope.Departments.Select(d => d.Code).OrderBy(c => c, StringComparer.Ordinal).ToArray());

    private static SignOffDepthDto ToDto(SignOffDepthConfiguration config) => new(
        config.ScopeKey,
        config.Depth,
        config.Steps.Select(s => s.RequiredApproverRole).ToList());

    /// <summary>Construit une PermissionScope à partir du corps ; null si aucune portée exploitable (→ 422 côté service).</summary>
    private static PermissionScope? BuildScope(bool allDepartments, IReadOnlyList<string>? departments)
    {
        if (allDepartments)
            return PermissionScope.AllDepartmentsScope();
        var codes = (departments ?? Array.Empty<string>())
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(Department.Of)
            .ToArray();
        return codes.Length == 0 ? null : PermissionScope.ForDepartments(codes);
    }

    /// <summary>Traduit l'AccessProfile résolu (BC-08) en ActorContext (BC-05). Le RoleCode canonique « P0x »
    /// est le préfixe du nom d'enum (« P07_Admin » → « P07 »), aligné sur RoleBasedSignOffAuthorization.</summary>
    private static ActorContext ToActor(AccessProfile profile) =>
        ActorContext.FromTrustedSession(profile.ProfileId, RoleCodeOf(profile.Role), profile.Role.ToString());

    private static string RoleCodeOf(Role role)
    {
        var name = role.ToString();
        var separator = name.IndexOf('_');
        return separator > 0 ? name[..separator] : name;
    }

    private static string ResolveEnvironmentSafely(ISystemEnvironment environment)
    {
        try { return environment.Resolve().ToString(); }
        catch { return EnvironmentKind.Unknown.ToString(); }
    }
}

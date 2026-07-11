using Edatadoc.Access;
using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  US-008 / ADR-032 — Surface HTTP de la table d'accès rôle → route (projection faisant autorité).
//
//  POURQUOI : la visibilité de navigation côté front est un MIROIR (routeAccess.ts) verrouillé contre
//  la table serveur. Cet endpoint EXPOSE la projection RÉELLE — les routeKeys ouverts au profil RÉSOLU
//  CÔTÉ SERVEUR (cookie x-sim-profile, borné NonProduction) — pour (1) permettre au client de se caler
//  sur l'autorité serveur si besoin et (2) matérialiser que le serveur reste l'autorité (défense en
//  profondeur). AUCUNE logique métier ici (ADR-001) : on projette RouteAccessMap.Default(matrice testée).
//
//  Non-divulgation : la réponse ne contient QUE des clés de route de nav (aucune existence de ressource,
//  aucun libellé confidentiel). Le masquage UI ne remplace jamais la garde serveur des API de données.
// ================================================================================================

/// <summary>Mappe l'endpoint de projection de la table rôle → route (US-008).</summary>
public static class AccessRoutesApiEndpoints
{
    public static IEndpointRouteBuilder MapAccessRoutesApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // Routes de nav ouvertes au profil courant (projection de US-003). Tout profil résolu peut lire
        // SA propre liste (aucune donnée sensible) ; un profil forgé/inconnu est déjà refusé en amont par
        // SimulatedProfileValidationMiddleware (US-001 AC3).
        v1.MapGet("/access/my-routes", (HttpContext ctx, AccessModule access, IAccessProfileStore profiles) =>
        {
            var caller = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var map = RouteAccessMap.Default(access.Matrix);
            return Results.Ok(map.AllowedRoutes(caller));
        });

        return app;
    }
}

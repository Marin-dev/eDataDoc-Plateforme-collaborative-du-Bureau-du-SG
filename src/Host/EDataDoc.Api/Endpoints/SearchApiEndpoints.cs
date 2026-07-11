using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Search.Application;
using EDataDoc.Modules.Search.Domain;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'ALIGNEMENT T-006 — Surface HTTP du Bounded Context BC-07 (Recherche légère cloisonnée).
//
//  POURQUOI : SearchService était testé mais SANS surface HTTP montée ; le front (searchApi.ts, écran
//  de recherche) appelait GET /api/v1/search?q=... en 404 (R-G5-07). Ce endpoint EXPOSE le service
//  TESTÉ — AUCUNE logique métier (ADR-001). Read-only, léger, non-IA (R-SRC-01) : le filtrage par droits
//  est fait CÔTÉ SERVICE (R-SRC-02) ; le client n'envoie QUE le terme (jamais d'identité/portée, SEC-REQ-05).
// ================================================================================================
public static class SearchApiEndpoints
{
    public static IEndpointRouteBuilder MapSearchApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        v1.MapGet("/search", async (
            string? q, int? maxResults,
            HttpContext ctx, SearchService search, IAccessProfileStore profiles, CancellationToken ct) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var query = new SearchQuery { RawTerm = q ?? string.Empty, MaxResults = maxResults ?? SearchQuery.DefaultMaxResults };

            try
            {
                var results = await search.SearchAsync(profile, query, ct);
                return Results.Ok(results);
            }
            catch (SearchValidationException)
            {
                // Message neutre : aucune fuite sur l'index/le contenu (le front affiche « requête invalide »).
                return Results.Json(new { error = "invalid_query" }, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (SearchEngineUnavailableException)
            {
                // 503 : le front affiche l'état Erreur + « Réessayer » (aucun résultat partiel non filtré).
                return Results.Json(new { error = "search_unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        });

        return app;
    }
}

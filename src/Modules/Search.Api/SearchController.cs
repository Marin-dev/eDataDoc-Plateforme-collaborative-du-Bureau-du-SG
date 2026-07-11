using EDataDoc.Modules.Search.Application;
using EDataDoc.Modules.Search.Application.Ports;
using EDataDoc.Modules.Search.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EDataDoc.Modules.Search.Api;

/// <summary>
/// API de recherche légère cloisonnée (BC-07, US-080).
///
/// Surface volontairement réduite et read-only : un seul <c>GET</c>. L'identité et la portée sont
/// résolues depuis la SESSION serveur (jamais un champ client) : le client ne peut donc pas élargir son
/// périmètre (SEC-REQ-05, refus par défaut). Le filtrage par droits est fait CÔTÉ SERVEUR (R-SRC-02) —
/// la réponse ne contient jamais une entrée hors périmètre (AB-06). Aucun contenu ne sort de la
/// frontière de résidence (R-SRC-01, SEC-REQ-23).
///
/// Mapping des états (US-080) :
/// <list type="bullet">
///   <item>200 : résultats autorisés (liste éventuellement vide → état Vide guidant côté front).</item>
///   <item>400 : requête invalide/hors bornes (validation serveur) — message neutre.</item>
///   <item>401 : non authentifié.</item>
///   <item>503 : moteur indisponible → état Erreur + retry (aucun résultat partiel non filtré).</item>
/// </list>
/// </summary>
[ApiController]
[Route("api/v1/search")]
public sealed class SearchController : ControllerBase
{
    private readonly SearchService _search;
    private readonly ISearchUserProfileProvider _profileProvider;

    public SearchController(SearchService search, ISearchUserProfileProvider profileProvider)
    {
        _search = search;
        _profileProvider = profileProvider;
    }

    /// <summary>Recherche légère pour l'utilisateur courant, filtrée serveur selon son Access Profile.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(SearchResults), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Search(
        [FromQuery(Name = "q")] string? q,
        [FromQuery] int maxResults = SearchQuery.DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        var reader = await _profileProvider.GetCurrentAsync(cancellationToken);
        if (reader is null)
            return Unauthorized();

        try
        {
            var results = await _search.SearchAsync(
                reader,
                new SearchQuery { RawTerm = q ?? string.Empty, MaxResults = maxResults },
                cancellationToken);
            return Ok(results);
        }
        catch (SearchValidationException)
        {
            // Message neutre : ne révèle aucune information sur l'index ni le contenu.
            return BadRequest(new { error = "invalid_query" });
        }
        catch (SearchEngineUnavailableException)
        {
            // 503 : le front affiche l'état Erreur avec « Réessayer » (aucun résultat partiel).
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "search_unavailable" });
        }
    }
}

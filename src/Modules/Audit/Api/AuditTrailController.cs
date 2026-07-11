using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EDataDoc.Modules.Audit.Api;

/// <summary>
/// API **lecture seule** du journal d'audit (BC-10).
///
/// Surface volontairement réduite (SEC-REQ-15) : aucun POST/PUT/DELETE — le journal n'est jamais
/// écrit par un client ; il est alimenté en interne par l'outbox (consommateur idempotent).
/// L'autorisation (rôle P07/audit) est portée par la garde d'accès serveur (US-003) : un accès
/// refusé renvoie 403 **sans révéler** le contenu ni l'existence des entrées (US-004).
/// </summary>
[ApiController]
[Route("api/v1/audit")]
public sealed class AuditTrailController : ControllerBase
{
    private readonly AuditTrailReader _reader;

    public AuditTrailController(AuditTrailReader reader) => _reader = reader;

    /// <summary>Lit le journal filtré par périmètre, pour un contexte habilité.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AuditEventView>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAuditTrail(
        [FromQuery] string? missionId,
        [FromQuery] string? targetId,
        [FromQuery] int maxResults = 100,
        CancellationToken cancellationToken = default)
    {
        // Contexte résolu côté serveur depuis le principal authentifié (identité/rôle de confiance,
        // SEC-REQ-17 / AB-09). En MVP (auth simulée), fournis par le middleware d'AccessProfile (BC-08).
        var context = ResolveTrustedContext(missionId);

        var query = new AuditTrailQuery
        {
            MissionId = missionId,
            TargetId = targetId,
            MaxResults = maxResults,
        };

        try
        {
            var entries = await _reader.ReadAsync(context, query, cancellationToken);
            return Ok(entries);
        }
        catch (AuditAccessDeniedException)
        {
            // Pas de détail : ne révèle ni l'existence ni le contenu du journal (non-leakage).
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Accès refusé.");
        }
    }

    /// <summary>
    /// Résout le contexte d'audit depuis l'identité **serveur** courante. L'identité et le rôle
    /// proviennent du principal authentifié (claims), jamais d'un champ fourni par le client.
    /// </summary>
    private AuditReadContext ResolveTrustedContext(string? missionScope)
    {
        var actorId = User.FindFirst("sub")?.Value
                      ?? User.Identity?.Name
                      ?? "anonymous";
        var role = User.FindFirst("role")?.Value ?? string.Empty;
        return new AuditReadContext(actorId, role, missionScope);
    }
}

using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Audit.Application;
using EDataDoc.Modules.Audit.Application.Ports;
using EDataDoc.Modules.Audit.Domain;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'ALIGNEMENT T-006 — Surface HTTP du Bounded Context BC-10 (Audit trail, lecture seule).
//
//  POURQUOI : le service AuditTrailReader était testé mais SANS surface HTTP montée dans le host ; le
//  front (auditApi.ts, écran « Journal d'audit ») appelait GET /api/v1/audit qui répondait 404 (R-G5-07).
//  Ce endpoint EXPOSE le service TESTÉ — AUCUNE logique métier (ADR-001). Read-only strict (SEC-REQ-15) :
//  aucun POST/PUT/DELETE. L'autorisation de LECTURE (P07 Admin) est portée par la garde serveur DÉJÀ
//  branchée (IAuditReadAuthorization -> HostAuditReadAuthorization) : un accès refusé => 403 neutre,
//  sans révéler ni l'existence ni le contenu du journal (US-004).
// ================================================================================================
public static class AuditApiEndpoints
{
    public static IEndpointRouteBuilder MapAuditApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        v1.MapGet("/audit", async (
            string? missionId, string? targetId, string? version, string? eventType, int? maxResults,
            HttpContext ctx, AuditTrailReader reader, IAccessProfileStore profiles, CancellationToken ct) =>
        {
            // Contexte d'audit résolu CÔTÉ SERVEUR depuis le profil simulé courant (jamais un champ client) :
            // l'identité (ProfileId) et le rôle (Role) sont de confiance serveur (SEC-REQ-17 / AB-09).
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var context = new AuditReadContext(profile.ProfileId, profile.Role.ToString(), missionId);
            var query = new AuditTrailQuery
            {
                MissionId = missionId,
                TargetId = targetId,
                // US-053 (R-AUDIT-09) : filtres de consultation VALIDÉS et BORNÉS côté serveur.
                //  - version : borné en longueur (anti-abus), sinon appliqué tel quel à la source.
                //  - eventType (« étape ») : VALIDÉ contre le catalogue fermé BC-10 — un code inconnu est
                //    IGNORÉ (jamais appliqué : ni fuite, ni requête arbitraire), pas de 4xx bavard.
                Version = BoundVersion(version),
                EventTypeCode = ValidEventType(eventType),
                MaxResults = maxResults ?? 100,
            };

            try
            {
                var entries = await reader.ReadAsync(context, query, ct);
                return Results.Ok(entries);
            }
            catch (AuditAccessDeniedException)
            {
                // Non-leakage : ni existence ni contenu du journal (US-004).
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
        });

        return app;
    }

    /// <summary>Borne la version demandée en longueur (anti-abus). Vide/blanc → null (aucun filtre).</summary>
    private static string? BoundVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return null;
        var trimmed = version.Trim();
        return trimmed.Length > 64 ? trimmed[..64] : trimmed;
    }

    /// <summary>
    /// Valide le code d'« étape » contre le catalogue fermé BC-10 (<see cref="AuditEventType.FromCode"/>).
    /// Un code inconnu/malformé est IGNORÉ (null) : le filtre ne s'applique pas, aucune requête arbitraire
    /// n'atteint le store (défense en profondeur — la validation d'entrée reste côté serveur).
    /// </summary>
    private static string? ValidEventType(string? eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType)) return null;
        try { return AuditEventType.FromCode(eventType.Trim()).Code; }
        catch (AuditValidationException) { return null; }
    }
}

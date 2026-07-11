using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Notifications.Application;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'ALIGNEMENT T-006 — Surface HTTP du Bounded Context BC-09 (Centre de notifications).
//
//  POURQUOI : NotificationCenterReader / MarkNotificationReadService étaient testés mais SANS surface
//  HTTP montée ; le front (notificationsApi.ts, centre de notifications) appelait /api/v1/notifications*
//  en 404 (R-G5-07). Ces endpoints EXPOSENT les services TESTÉS — AUCUNE logique métier (ADR-001).
//  Plateforme uniquement (DEC-0015) : aucune émission côté client ; le refus « marquer lu » est un 404
//  neutre (anti-IDOR). Le profil lecteur est résolu CÔTÉ SERVEUR (jamais un champ client).
// ================================================================================================
public static class NotificationsApiEndpoints
{
    public static IEndpointRouteBuilder MapNotificationsApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- US-005 / US-037 : centre regroupé par mission, filtré serveur selon le PermissionScope. -----
        v1.MapGet("/notifications", async (
            string? missionId, int? maxResults,
            HttpContext ctx, NotificationCenterReader reader, IAccessProfileStore profiles, CancellationToken ct) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var query = new NotificationQuery { MissionId = missionId, MaxResults = maxResults ?? NotificationQuery.DefaultMaxResults };
            var groups = await reader.ReadAsync(profile, query, ct);
            return Results.Ok(groups);
        });

        // --- Accusé de lecture (reste DANS la plateforme, SEC-REQ-25). 404 neutre hors périmètre. --------
        v1.MapPost("/notifications/{notificationId}/read", async (
            string notificationId,
            HttpContext ctx, MarkNotificationReadService markRead, IAccessProfileStore profiles, CancellationToken ct) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            if (!Guid.TryParse(notificationId, out var id))
                return Results.StatusCode(StatusCodes.Status404NotFound);

            try
            {
                await markRead.MarkAsReadAsync(profile, id, ct);
                return Results.StatusCode(StatusCodes.Status204NoContent);
            }
            catch (NotificationAccessDeniedException)
            {
                // 404 neutre : ne révèle ni existence ni appartenance d'une notification hors périmètre.
                return Results.StatusCode(StatusCodes.Status404NotFound);
            }
        });

        return app;
    }
}

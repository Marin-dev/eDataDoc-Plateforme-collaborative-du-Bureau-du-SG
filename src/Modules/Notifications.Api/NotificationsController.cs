using EDataDoc.Modules.Notifications.Application;
using EDataDoc.Modules.Notifications.Application.Ports;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EDataDoc.Modules.Notifications.Api;

/// <summary>
/// API du centre de notifications (BC-09).
///
/// Surface volontairement réduite (DEC-0015 : plateforme uniquement) :
/// <list type="bullet">
///   <item><c>GET</c> le centre regroupé par mission, <b>filtré serveur</b> selon le PermissionScope
///     du lecteur (résolu depuis la session, jamais un champ client).</item>
///   <item><c>POST .../read</c> : accusé de lecture, action qui reste DANS la plateforme (SEC-REQ-25).</item>
/// </list>
/// AUCUN endpoint de création côté client : les notifications sont émises en interne par les
/// événements des BC producteurs (BC-03/BC-05). Le refus « marquer lu » est un 404 neutre (anti-IDOR).
/// </summary>
[ApiController]
[Route("api/v1/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly NotificationCenterReader _reader;
    private readonly MarkNotificationReadService _markRead;
    private readonly INotificationReaderProfileProvider _profileProvider;

    public NotificationsController(
        NotificationCenterReader reader,
        MarkNotificationReadService markRead,
        INotificationReaderProfileProvider profileProvider)
    {
        _reader = reader;
        _markRead = markRead;
        _profileProvider = profileProvider;
    }

    /// <summary>Lit le centre de notifications du lecteur courant, regroupé par mission.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MissionNotificationGroupView>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] string? missionId,
        [FromQuery] int maxResults = NotificationQuery.DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        var reader = await _profileProvider.GetCurrentAsync(cancellationToken);
        if (reader is null)
            return Unauthorized();

        var query = new NotificationQuery { MissionId = missionId, MaxResults = maxResults };
        var groups = await _reader.ReadAsync(reader, query, cancellationToken);
        return Ok(groups);
    }

    /// <summary>Marque une notification comme lue (accusé de lecture, reste dans la plateforme).</summary>
    [HttpPost("{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var reader = await _profileProvider.GetCurrentAsync(cancellationToken);
        if (reader is null)
            return Unauthorized();

        try
        {
            await _markRead.MarkAsReadAsync(reader, notificationId, cancellationToken);
            return NoContent();
        }
        catch (NotificationAccessDeniedException)
        {
            // 404 neutre : ne révèle ni l'existence ni l'appartenance d'une notification hors périmètre.
            return NotFound();
        }
    }
}

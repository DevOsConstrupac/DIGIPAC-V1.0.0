using Digipac.Notifications;
using Digipac.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
[AllowReadOnlyRoles("Marcar como leídos o descartar los avisos propios no modifica registros operativos.")]
public sealed class NotificationsController(INotificationService notifications, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<NotificationListResponse>> Get(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
        => Ok(await notifications.GetForUserAsync(currentUser.RequireId(), unreadOnly, take, cancellationToken));

    [HttpPost("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id, CancellationToken cancellationToken)
    {
        await notifications.MarkReadAsync(currentUser.RequireId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPost("dismiss")]
    public async Task<ActionResult<object>> DismissForEntity(
        [FromQuery] string entityType,
        [FromQuery] int entityId,
        CancellationToken cancellationToken)
    {
        var dismissed = await notifications.DismissForEntityAsync(currentUser.RequireId(), entityType, entityId, cancellationToken);
        return Ok(new { dismissed });
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<object>> MarkAllRead(CancellationToken cancellationToken)
    {
        var updated = await notifications.MarkAllReadAsync(currentUser.RequireId(), cancellationToken);
        return Ok(new { updated });
    }
}

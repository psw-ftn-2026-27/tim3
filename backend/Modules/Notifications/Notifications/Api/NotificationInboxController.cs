using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Core.NotificationInbox;
using Notifications.Core.Notifications;
using Shared.Api;
using Shared.Domain;

namespace Notifications.Api;

// The recipient always comes from the token, never from the request (P2).
[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationInboxController : ControllerBase
{
    private readonly NotificationInboxService _inboxService;
    private readonly NotificationInboxQueries _inboxQueries;

    public NotificationInboxController(NotificationInboxService inboxService, NotificationInboxQueries inboxQueries)
    {
        _inboxService = inboxService;
        _inboxQueries = inboxQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<NotificationDto>>> GetNotifications(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _inboxQueries.GetNotificationsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadNotificationCountDto>> GetUnreadCount()
    {
        return await _inboxQueries.GetUnreadCountAsync(User.GetUserId());
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult> MarkAsRead(Guid id)
    {
        await _inboxService.MarkAsReadAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<ActionResult> MarkAllAsRead()
    {
        await _inboxService.MarkAllAsReadAsync(User.GetUserId());
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteNotification(Guid id)
    {
        await _inboxService.DeleteNotificationAsync(id, User.GetUserId());
        return NoContent();
    }
}

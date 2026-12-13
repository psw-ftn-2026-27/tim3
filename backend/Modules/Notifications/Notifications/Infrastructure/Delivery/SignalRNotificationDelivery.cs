using Microsoft.AspNetCore.SignalR;
using Notifications.Core;
using Notifications.Core.Notifications;

namespace Notifications.Infrastructure.Delivery;

// Clients.User reaches every open connection of the recipient and nobody else. A recipient
// without an open connection gets nothing here and sees the saved notification on the next load.
internal sealed class SignalRNotificationDelivery : INotificationDelivery
{
    private readonly IHubContext<NotificationsHub> _hubContext;

    public SignalRNotificationDelivery(IHubContext<NotificationsHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task DeliverAsync(Guid recipientId, NotificationDto notification)
    {
        await _hubContext.Clients.User(recipientId.ToString()).SendAsync("notificationReceived", notification);
    }
}

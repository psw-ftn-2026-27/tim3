using Notifications.Core.Notifications;

namespace Notifications.Core;

// Delivers an already saved notification to the recipient's open connections, if there are any.
public interface INotificationDelivery
{
    Task DeliverAsync(Guid recipientId, NotificationDto notification);
}

using Notifications.Core.NotificationInbox;
using Shared.Domain;

namespace Notifications.Core.Notifications;

public interface INotificationReadRepository
{
    Task<PageResult<NotificationDto>> GetByRecipientAsync(Guid recipientId, int page, int pageSize);
    Task<int> CountUnreadAsync(Guid recipientId);
}

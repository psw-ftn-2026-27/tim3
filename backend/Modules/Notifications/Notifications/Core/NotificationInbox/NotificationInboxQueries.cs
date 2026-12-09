using Notifications.Core.Notifications;
using Shared.Domain;

namespace Notifications.Core.NotificationInbox;

public sealed class NotificationInboxQueries
{
    private readonly INotificationReadRepository _notificationReadRepository;

    public NotificationInboxQueries(INotificationReadRepository notificationReadRepository)
    {
        _notificationReadRepository = notificationReadRepository;
    }

    public async Task<PageResult<NotificationDto>> GetNotificationsAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return await _notificationReadRepository.GetByRecipientAsync(userId, page, pageSize);
    }

    public async Task<UnreadNotificationCountDto> GetUnreadCountAsync(Guid userId)
    {
        return new UnreadNotificationCountDto(await _notificationReadRepository.CountUnreadAsync(userId));
    }
}

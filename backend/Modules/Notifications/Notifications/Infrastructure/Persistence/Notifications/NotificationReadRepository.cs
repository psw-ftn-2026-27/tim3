using Microsoft.EntityFrameworkCore;
using Notifications.Core.NotificationInbox;
using Notifications.Core.Notifications;
using Shared.Domain;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal sealed class NotificationReadRepository : INotificationReadRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationReadRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<NotificationDto>> GetByRecipientAsync(Guid recipientId, int page, int pageSize)
    {
        var notifications = _dbContext.Notifications
            .Where(notification => notification.RecipientId == recipientId)
            .OrderByDescending(notification => notification.CreatedAt);

        var totalCount = await notifications.CountAsync();
        var items = await notifications
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.Title,
                notification.Text,
                notification.Link == null ? null : notification.Link.Value,
                notification.CreatedAt,
                notification.ReadAt != null))
            .ToListAsync();

        return new PageResult<NotificationDto>(items, totalCount);
    }

    public async Task<int> CountUnreadAsync(Guid recipientId)
    {
        return await _dbContext.Notifications
            .CountAsync(notification => notification.RecipientId == recipientId && notification.ReadAt == null);
    }
}

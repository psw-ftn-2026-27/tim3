using Microsoft.EntityFrameworkCore;
using Notifications.Core.Notifications;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal sealed class NotificationRepository : INotificationRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Notification?> GetByIdAsync(Guid id)
    {
        return await _dbContext.Notifications.SingleOrDefaultAsync(notification => notification.Id == id);
    }

    public async Task<List<Notification>> GetUnreadByRecipientAsync(Guid recipientId)
    {
        return await _dbContext.Notifications
            .Where(notification => notification.RecipientId == recipientId && notification.ReadAt == null)
            .ToListAsync();
    }

    public void Add(Notification notification)
    {
        _dbContext.Notifications.Add(notification);
    }

    public void Remove(Notification notification)
    {
        _dbContext.Notifications.Remove(notification);
    }
}

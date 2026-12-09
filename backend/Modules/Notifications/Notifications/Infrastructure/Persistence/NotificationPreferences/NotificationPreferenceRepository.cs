using Microsoft.EntityFrameworkCore;
using Notifications.Core.NotificationPreferences;

namespace Notifications.Infrastructure.Persistence.NotificationPreferences;

internal sealed class NotificationPreferenceRepository : INotificationPreferenceRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationPreferenceRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<NotificationPreference?> GetByUserAsync(Guid userId)
    {
        return await _dbContext.NotificationPreferences.SingleOrDefaultAsync(preference => preference.UserId == userId);
    }

    public void Add(NotificationPreference preference)
    {
        _dbContext.NotificationPreferences.Add(preference);
    }
}

using Microsoft.EntityFrameworkCore;
using Notifications.Core.NotificationPreferences;

namespace Notifications.Infrastructure.Persistence.NotificationPreferences;

internal sealed class NotificationPreferenceReadRepository : INotificationPreferenceReadRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationPreferenceReadRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<string>> GetDisabledTypeKeysAsync(Guid userId)
    {
        var disabledTypeKeys = await _dbContext.NotificationPreferences
            .Where(preference => preference.UserId == userId)
            .Select(preference => EF.Property<List<string>>(preference, "_disabledTypeKeys"))
            .SingleOrDefaultAsync();

        return disabledTypeKeys ?? [];
    }
}

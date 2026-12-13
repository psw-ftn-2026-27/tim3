namespace Notifications.Core.NotificationPreferences;

public interface INotificationPreferenceReadRepository
{
    Task<List<string>> GetDisabledTypeKeysAsync(Guid userId);
}

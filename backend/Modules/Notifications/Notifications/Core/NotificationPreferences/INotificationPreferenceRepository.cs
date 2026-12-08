namespace Notifications.Core.NotificationPreferences;

public interface INotificationPreferenceRepository
{
    Task<NotificationPreference?> GetByUserAsync(Guid userId);
    void Add(NotificationPreference preference);
}

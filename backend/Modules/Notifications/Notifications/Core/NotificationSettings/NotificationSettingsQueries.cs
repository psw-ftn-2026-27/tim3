using Notifications.Core.Notifications;
using Notifications.Core.NotificationPreferences;

namespace Notifications.Core.NotificationSettings;

public sealed class NotificationSettingsQueries
{
    private readonly INotificationPreferenceReadRepository _preferenceReadRepository;

    public NotificationSettingsQueries(INotificationPreferenceReadRepository preferenceReadRepository)
    {
        _preferenceReadRepository = preferenceReadRepository;
    }

    // Every registered type, grouped by module (P1). Only disabled keys are stored, so a user
    // without a record sees every type enabled (P2).
    public async Task<List<NotificationModuleSettingsDto>> GetPreferencesAsync(Guid userId)
    {
        var disabledTypeKeys = await _preferenceReadRepository.GetDisabledTypeKeysAsync(userId);

        return NotificationTypeRegistry.All
            .GroupBy(registration => registration.Module)
            .Select(module => new NotificationModuleSettingsDto(
                module.Key,
                module
                    .Select(registration => new NotificationTypeSettingDto(
                        registration.Key,
                        registration.DisplayName,
                        !disabledTypeKeys.Contains(registration.Key)))
                    .ToList()))
            .ToList();
    }
}

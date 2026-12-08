using Notifications.Core.Notifications;
using Notifications.Core.NotificationPreferences;

namespace Notifications.Core.NotificationSettings;

public sealed class NotificationSettingsService
{
    private readonly INotificationPreferenceRepository _preferenceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationSettingsService(INotificationPreferenceRepository preferenceRepository, IUnitOfWork unitOfWork)
    {
        _preferenceRepository = preferenceRepository;
        _unitOfWork = unitOfWork;
    }

    // The client sends the state of the switch, so one command covers both directions.
    // The record is created on the user's first change; an unregistered key is rejected by the registry.
    public async Task SetTypeEnabledAsync(Guid userId, string typeKey, bool enabled)
    {
        var type = NotificationTypeRegistry.Resolve(typeKey);

        var preference = await _preferenceRepository.GetByUserAsync(userId);
        if (preference is null)
        {
            preference = new NotificationPreference(userId);
            _preferenceRepository.Add(preference);
        }

        if (enabled)
        {
            preference.Enable(type);
        }
        else
        {
            preference.Disable(type);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}

using Notifications.Contracts;
using Notifications.Core.Notifications;
using Notifications.Core.NotificationPreferences;

namespace Notifications.Core.NotificationSending;

// Other modules send through INotificationsApi, in this module's own transaction:
// the caller has already saved its own change, so a failure here does not undo it.
// Delivery comes after the save, so a failed delivery leaves the notification saved.
// The recipient's preference decides whether the notification is created at all (P3);
// a recipient who changed nothing gets defaults in memory, which are never saved.
internal sealed class NotificationsApi : INotificationsApi
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationPreferenceRepository _preferenceRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationDelivery _notificationDelivery;
    private readonly IOpenConnections _openConnections;

    public NotificationsApi(
        INotificationRepository notificationRepository,
        INotificationPreferenceRepository preferenceRepository,
        IUnitOfWork unitOfWork,
        INotificationDelivery notificationDelivery,
        IOpenConnections openConnections)
    {
        _notificationRepository = notificationRepository;
        _preferenceRepository = preferenceRepository;
        _unitOfWork = unitOfWork;
        _notificationDelivery = notificationDelivery;
        _openConnections = openConnections;
    }

    public async Task SendAsync(Guid recipientId, string typeKey, string title, string text, string? link = null)
    {
        var type = NotificationTypeRegistry.Resolve(typeKey);
        var preference = await _preferenceRepository.GetByUserAsync(recipientId)
            ?? new NotificationPreference(recipientId);

        var notification = preference.Notify(type, title, text, link);
        if (notification is null)
        {
            return;
        }

        _notificationRepository.Add(notification);
        await _unitOfWork.SaveChangesAsync();

        await _notificationDelivery.DeliverAsync(recipientId, new NotificationDto(
            notification.Id,
            notification.Title,
            notification.Text,
            notification.Link?.Value,
            notification.CreatedAt,
            notification.ReadAt != null));
    }

    public void CloseConnections(Guid userId)
    {
        _openConnections.CloseAll(userId);
    }
}

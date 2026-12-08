using Notifications.Contracts;
using Notifications.Core.Notifications;

namespace Notifications.Core.NotificationSending;

// Other modules send through INotificationsApi, in this module's own transaction:
// the caller has already saved its own change, so a failure here does not undo it.
// Delivery comes after the save, so a failed delivery leaves the notification saved (P3).
internal sealed class NotificationsApi : INotificationsApi
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationDelivery _notificationDelivery;

    public NotificationsApi(
        INotificationRepository notificationRepository,
        IUnitOfWork unitOfWork,
        INotificationDelivery notificationDelivery)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
        _notificationDelivery = notificationDelivery;
    }

    public async Task SendAsync(Guid recipientId, string typeKey, string title, string text, string? link = null)
    {
        var type = NotificationTypeRegistry.Resolve(typeKey);

        var notification = new Notification(recipientId, type, title, text, link);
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
}

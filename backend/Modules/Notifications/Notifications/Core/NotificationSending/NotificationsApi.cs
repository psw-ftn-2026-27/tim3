using Notifications.Contracts;
using Notifications.Core.Notifications;

namespace Notifications.Core.NotificationSending;

// Other modules send through INotificationsApi, in this module's own transaction:
// the caller has already saved its own change, so a failure here does not undo it.
internal sealed class NotificationsApi : INotificationsApi
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationsApi(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task SendAsync(Guid recipientId, string typeKey, string title, string text, string? link = null)
    {
        var type = NotificationTypeRegistry.Resolve(typeKey);

        _notificationRepository.Add(new Notification(recipientId, type, title, text, link));
        await _unitOfWork.SaveChangesAsync();
    }
}

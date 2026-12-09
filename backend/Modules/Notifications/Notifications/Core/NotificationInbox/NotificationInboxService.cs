using Notifications.Core.Notifications;
using Shared.Domain.Exceptions;

namespace Notifications.Core.NotificationInbox;

// A notification that does not exist is a 404; someone else's notification is rejected by the aggregate.
public sealed class NotificationInboxService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationInboxService(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task MarkAsReadAsync(Guid notificationId, Guid userId)
    {
        var notification = await GetNotificationAsync(notificationId);

        notification.MarkAsRead(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        var notifications = await _notificationRepository.GetUnreadByRecipientAsync(userId);

        foreach (var notification in notifications)
        {
            notification.MarkAsRead(userId);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteNotificationAsync(Guid notificationId, Guid userId)
    {
        var notification = await GetNotificationAsync(notificationId);

        notification.EnsureBelongsTo(userId);
        _notificationRepository.Remove(notification);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Notification> GetNotificationAsync(Guid notificationId)
    {
        return await _notificationRepository.GetByIdAsync(notificationId)
            ?? throw new NotFoundException("The notification does not exist.");
    }
}

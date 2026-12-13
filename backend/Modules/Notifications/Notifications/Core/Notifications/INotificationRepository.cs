namespace Notifications.Core.Notifications;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id);
    Task<List<Notification>> GetUnreadByRecipientAsync(Guid recipientId);
    void Add(Notification notification);
    void Remove(Notification notification);
}

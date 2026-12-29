namespace Notifications.Contracts;

// The only part of Notifications other modules may see. A module sends a notification with primitives
// only and never learns how it is stored or delivered. The type key must be registered in
// NotificationTypeRegistry; an unregistered key is rejected.
public interface INotificationsApi
{
    Task SendAsync(Guid recipientId, string typeKey, string title, string text, string? link = null);

    // Closes every open connection of the user and tells their pages not to reconnect. It does not
    // forbid a new connection; a user without an open connection is left as they are.
    void CloseConnections(Guid userId);
}

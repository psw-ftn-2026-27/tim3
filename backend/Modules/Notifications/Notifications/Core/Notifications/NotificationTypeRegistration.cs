namespace Notifications.Core.Notifications;

// One registered type: its permanent key, the name the user sees, and the module that sends it.
public sealed record NotificationTypeRegistration(string Key, string DisplayName, string Module);

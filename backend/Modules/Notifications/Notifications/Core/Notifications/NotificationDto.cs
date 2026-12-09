namespace Notifications.Core.Notifications;

public sealed record NotificationDto(Guid Id, string Title, string Text, string? Link, DateTime CreatedAt, bool IsRead);

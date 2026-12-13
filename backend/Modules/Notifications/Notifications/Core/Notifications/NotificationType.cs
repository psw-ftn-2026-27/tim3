using System.Text.RegularExpressions;
using Shared.Domain.Exceptions;

namespace Notifications.Core.Notifications;

// A permanent key of the form module.event, e.g. chats.moderation (P8).
// The key is stored with every notification, so it never changes once a type is in use.
public sealed record NotificationType
{
    private static readonly Regex KeyShape = new("^[a-z]+\\.[a-z]+(-[a-z]+)*$");

    public string Key { get; private init; }

    private NotificationType()
    {
        Key = null!;
    }

    public NotificationType(string key)
    {
        if (!KeyShape.IsMatch(key))
        {
            throw new DomainException("A notification type key must have the form module.event, e.g. chats.moderation.");
        }

        Key = key;
    }
}

using Shared.Domain.Exceptions;

namespace Notifications.Core.Notifications;

// The address of a page inside the application, e.g. /chat/tours/... (P1).
// Only a relative address is accepted (no //host and no backslash, which browsers read as one),
// so a notification can never send the user to another site.
public sealed record NotificationLink
{
    public string Value { get; private init; }

    private NotificationLink()
    {
        Value = null!;
    }

    public NotificationLink(string value)
    {
        if (!value.StartsWith('/') || value.StartsWith("//") || value.Contains('\\'))
        {
            throw new DomainException("A notification link must be a relative address inside the application, e.g. /chat/tours/....");
        }

        Value = value;
    }
}

using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Notifications.Core.Notifications;

// One notification is one aggregate, so a user's inbox is never a list that grows without bound.
// The aggregate does not check that the recipient exists; the sending module already has its user's ID.
public sealed class Notification : AggregateRoot
{
    public Guid RecipientId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; }
    public string Text { get; private set; }
    public NotificationLink? Link { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ReadAt { get; private set; }

    private Notification()
    {
        Type = null!;
        Title = null!;
        Text = null!;
    }

    public Notification(Guid recipientId, NotificationType type, string title, string text, string? link)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A notification needs a title.");
        }
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("A notification needs a text.");
        }

        RecipientId = recipientId;
        Type = type;
        Title = title;
        Text = text;
        Link = link is null ? null : new NotificationLink(link);
        CreatedAt = DateTime.UtcNow;
    }

    public void MarkAsRead(Guid userId)
    {
        EnsureBelongsTo(userId);

        if (ReadAt is null)
        {
            ReadAt = DateTime.UtcNow;
        }
    }

    public void EnsureBelongsTo(Guid userId)
    {
        if (userId != RecipientId)
        {
            throw new DomainException("This notification belongs to another user.");
        }
    }
}

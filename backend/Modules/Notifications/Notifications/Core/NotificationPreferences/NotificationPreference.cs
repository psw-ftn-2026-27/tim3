using Notifications.Core.Notifications;
using Shared.Domain;

namespace Notifications.Core.NotificationPreferences;

// One user's choice of which notification types they receive (P4). Only disabled types are kept,
// so a type nobody disabled, including one registered later, is enabled (P2). A user who changed
// nothing has no record; the sender then uses defaults made in memory.
public sealed class NotificationPreference : AggregateRoot
{
    public Guid UserId { get; private set; }
    // The keys change only through Disable and Enable, so outside code gets a read-only view.
    private readonly List<string> _disabledTypeKeys = [];
    public IReadOnlyList<string> DisabledTypeKeys => _disabledTypeKeys.AsReadOnly();

    private NotificationPreference() { }

    public NotificationPreference(Guid userId) : base(Guid.NewGuid())
    {
        UserId = userId;
    }

    // Takes a type from NotificationTypeRegistry, so an unregistered type cannot be disabled (P1).
    // Disabling again changes nothing, and notifications already received stay (P5).
    public void Disable(NotificationType type)
    {
        if (!_disabledTypeKeys.Contains(type.Key))
        {
            _disabledTypeKeys.Add(type.Key);
        }
    }

    // Enabling a type that is not disabled changes nothing.
    public void Enable(NotificationType type)
    {
        _disabledTypeKeys.Remove(type.Key);
    }

    public bool Accepts(NotificationType type)
    {
        return !_disabledTypeKeys.Contains(type.Key);
    }

    // A notification of a disabled type is never created, so it is neither saved nor delivered (P3).
    // The rules about the title, text and link stay in the Notification constructor.
    public Notification? Notify(NotificationType type, string title, string text, string? link)
    {
        if (!Accepts(type))
        {
            return null;
        }

        return new Notification(UserId, type, title, text, link);
    }
}

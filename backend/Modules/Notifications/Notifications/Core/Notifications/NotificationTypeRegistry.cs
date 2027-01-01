using Shared.Domain.Exceptions;

namespace Notifications.Core.Notifications;

// Every notification type the platform knows (P8). A team adds its type here in its own pull request,
// reviewed by the platform team; see "Kako modul koriste drugi" in the module README.
public static class NotificationTypeRegistry
{
    private static readonly List<NotificationTypeRegistration> Registrations =
    [
        new("chats.moderation", "Chat moderation", "Chats"),
        new("social.follow-request", "Follow requests", "Social"),
        new("social.follow-request-accepted", "Accepted follow requests", "Social"),
        new("social.blog-comment", "Blog comments", "Social"),
        new("social.club-join-request", "Club join requests", "Social"),
        new("social.club-invitation", "Club invitations", "Social"),
        new("social.club-membership", "Club membership changes", "Social"),
        new("social.club-outing", "Club outings", "Social"),
        new("social.club-story", "Club stories", "Social"),
        new("games.competition-finished", "Competition finished", "Games"),
        new("games.competition-invitation", "Competition invitations", "Games")
    ];

    // Every registered type, for the user's notification settings (P1).
    public static IReadOnlyList<NotificationTypeRegistration> All => Registrations.AsReadOnly();

    // Returns a new NotificationType on every call: each notification owns its own value object,
    // which EF requires of an owned type.
    public static NotificationType Resolve(string key)
    {
        var registration = Registrations.SingleOrDefault(registration => registration.Key == key);
        if (registration is null)
        {
            throw new DomainException($"The notification type '{key}' is not registered.");
        }

        return new NotificationType(registration.Key);
    }
}

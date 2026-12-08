using Notifications.Core.Notifications;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

internal static class NotificationSeed
{
    public static readonly Notification UnreadMuteOfExplorer;
    public static readonly Notification UnreadUnmuteOfExplorer;
    public static readonly Notification ReadMuteOfExplorer;
    public static readonly Notification UnreadMuteOfSecondExplorer;

    public static readonly Notification[] All;

    static NotificationSeed()
    {
        UnreadMuteOfExplorer = new Notification(
            WellKnownUsers.Explorer, NotificationTypeRegistry.Resolve("chats.moderation"),
            "You were muted in a chat", "A moderator muted you.",
            "/chat/tours/10000000-0000-0000-0000-000000000001");
        UnreadUnmuteOfExplorer = new Notification(
            WellKnownUsers.Explorer, NotificationTypeRegistry.Resolve("chats.moderation"),
            "You are no longer muted in a chat", "A moderator unmuted you.",
            "/chat/challenges/20000000-0000-0000-0000-000000000001");
        ReadMuteOfExplorer = new Notification(
            WellKnownUsers.Explorer, NotificationTypeRegistry.Resolve("chats.moderation"),
            "You were muted in a chat", "A moderator muted you.",
            null);
        ReadMuteOfExplorer.MarkAsRead(WellKnownUsers.Explorer);
        UnreadMuteOfSecondExplorer = new Notification(
            WellKnownUsers.SecondExplorer, NotificationTypeRegistry.Resolve("chats.moderation"),
            "You were muted in a chat", "A moderator muted you.",
            "/chat/tours/10000000-0000-0000-0000-000000000002");

        All = [UnreadMuteOfExplorer, UnreadUnmuteOfExplorer, ReadMuteOfExplorer, UnreadMuteOfSecondExplorer];
    }
}

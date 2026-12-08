using Notifications.Core.NotificationPreferences;
using Notifications.Core.Notifications;
using Shared.Tests;

namespace Chats.Tests.Integration.Seeds;

// A user of Notifications who turned off chat moderation notifications, so muting them must not notify them.
internal static class NotificationPreferenceSeed
{
    public static readonly NotificationPreference FifthExplorerWithChatModerationDisabled;

    public static readonly NotificationPreference[] All;

    static NotificationPreferenceSeed()
    {
        FifthExplorerWithChatModerationDisabled = new NotificationPreference(WellKnownUsers.FifthExplorer);
        FifthExplorerWithChatModerationDisabled.Disable(NotificationTypeRegistry.Resolve("chats.moderation"));

        All = [FifthExplorerWithChatModerationDisabled];
    }
}

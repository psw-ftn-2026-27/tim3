using Notifications.Core.NotificationPreferences;
using Notifications.Core.Notifications;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

internal static class NotificationPreferenceSeed
{
    public static readonly NotificationPreference ExplorerWithChatModerationDisabled;

    public static readonly NotificationPreference[] All;

    static NotificationPreferenceSeed()
    {
        ExplorerWithChatModerationDisabled = new NotificationPreference(WellKnownUsers.Explorer);
        ExplorerWithChatModerationDisabled.Disable(NotificationTypeRegistry.Resolve("chats.moderation"));

        All = [ExplorerWithChatModerationDisabled];
    }
}

using FluentAssertions;
using Notifications.Core.NotificationPreferences;
using Notifications.Core.Notifications;
using Xunit;

namespace Notifications.Tests.Unit;

public class NotificationPreferenceTests
{
    private static readonly Guid User = Guid.Parse("00000000-0000-0000-0000-000000000002");

    private static NotificationPreference PreferenceWithChatModerationDisabled()
    {
        var preference = new NotificationPreference(User);
        preference.Disable(new NotificationType("chats.moderation"));
        return preference;
    }

    [Fact]
    public void Notification_of_a_disabled_type_is_not_created()
    {
        var preference = PreferenceWithChatModerationDisabled();

        var notification = preference.Notify(
            new NotificationType("chats.moderation"), "You were muted in a chat", "A moderator muted you.", null);

        notification.Should().BeNull();
    }

    [Fact]
    public void Notification_of_a_type_enabled_again_is_created_for_the_user()
    {
        var preference = PreferenceWithChatModerationDisabled();
        preference.Enable(new NotificationType("chats.moderation"));

        var notification = preference.Notify(
            new NotificationType("chats.moderation"), "You were muted in a chat", "A moderator muted you.", null);

        notification.Should().NotBeNull();
        notification!.RecipientId.Should().Be(User);
    }
}

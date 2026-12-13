using FluentAssertions;
using Notifications.Core.Notifications;
using Shared.Domain.Exceptions;
using Xunit;

namespace Notifications.Tests.Unit;

public class NotificationTests
{
    private static readonly Guid Recipient = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid OtherUser = Guid.Parse("00000000-0000-0000-0000-000000000003");

    private static Notification UnreadNotificationOfRecipient()
    {
        return new Notification(
            Recipient, new NotificationType("chats.moderation"), "You were muted in a chat", "A moderator muted you.", "/chat/tours/1");
    }

    [Theory]
    [InlineData("", "A moderator muted you.")]
    [InlineData("   ", "A moderator muted you.")]
    [InlineData("You were muted in a chat", "")]
    [InlineData("You were muted in a chat", "   ")]
    public void Notification_without_a_title_or_a_text_is_rejected(string title, string text)
    {
        var creation = () => new Notification(Recipient, new NotificationType("chats.moderation"), title, text, null);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("chat/tours/1")]
    [InlineData("https://example.com/chat/tours/1")]
    [InlineData("//example.com/chat/tours/1")]
    [InlineData("/\\example.com")]
    public void Notification_whose_link_is_not_an_address_inside_the_application_is_rejected(string link)
    {
        var creation = () => new Notification(
            Recipient, new NotificationType("chats.moderation"), "You were muted in a chat", "A moderator muted you.", link);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Other_user_cannot_mark_the_notification_as_read()
    {
        var notification = UnreadNotificationOfRecipient();

        var marking = () => notification.MarkAsRead(OtherUser);

        marking.Should().Throw<DomainException>();
        notification.ReadAt.Should().BeNull();
    }

    [Fact]
    public void Marking_an_already_read_notification_again_changes_nothing()
    {
        var notification = UnreadNotificationOfRecipient();
        notification.MarkAsRead(Recipient);
        var firstReadAt = notification.ReadAt;

        notification.MarkAsRead(Recipient);

        notification.ReadAt.Should().Be(firstReadAt);
    }
}

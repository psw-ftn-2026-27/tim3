using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Notifications.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSending;

// The contract has no endpoint of its own, so the test calls it directly. Delivery goes through
// the real SignalR adapter: a recipient with no open connection gets nothing live, and the
// notification is still saved for the next load.
public class NotificationSendingTests : BaseIntegrationTest
{
    public NotificationSendingTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Notification_sent_to_a_user_without_an_open_connection_is_saved_unread_for_that_user()
    {
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        var unreadBefore = await CountUnreadNotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        await notificationsApi.SendAsync(
            WellKnownUsers.ThirdExplorer, "chats.moderation", "You were muted in a chat", "A moderator muted you.");

        (await CountUnreadNotificationsOfAsync(WellKnownUsers.ThirdExplorer)).Should().Be(unreadBefore + 1);
    }

    private async Task<int> CountUnreadNotificationsOfAsync(Guid userId)
    {
        using var context = Factory.CreateContext<NotificationsDbContext>();
        return await context.Notifications.CountAsync(stored => stored.RecipientId == userId && stored.ReadAt == null);
    }
}

using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationInbox;

public class NotificationInboxCommandTests : BaseIntegrationTest
{
    public NotificationInboxCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Recipient_marks_a_notification_as_read_and_it_is_read()
    {
        var notification = NotificationSeed.UnreadMuteOfExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/notifications/{notification.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        var stored = await context.Notifications.SingleAsync(stored => stored.Id == notification.Id);
        stored.ReadAt.Should().NotBeNull();
    }

    [Fact]
    public async Task User_cannot_mark_someone_elses_notification_as_read_and_it_stays_unread()
    {
        var notification = NotificationSeed.UnreadMuteOfSecondExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/notifications/{notification.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        var stored = await context.Notifications.SingleAsync(stored => stored.Id == notification.Id);
        stored.ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Notification_that_does_not_exist_cannot_be_marked_as_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var unreadBefore = await CountUnreadNotificationsAsync();

        var response = await client.PostAsync($"/api/notifications/{Guid.NewGuid()}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await CountUnreadNotificationsAsync()).Should().Be(unreadBefore);
    }

    [Fact]
    public async Task User_marks_all_notifications_as_read_and_has_no_unread_ones_left()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/notifications/read-all", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        (await context.Notifications.AnyAsync(stored =>
            stored.RecipientId == WellKnownUsers.Explorer && stored.ReadAt == null)).Should().BeFalse();
        var othersNotification = await context.Notifications.SingleAsync(
            stored => stored.Id == NotificationSeed.UnreadMuteOfSecondExplorer.Id);
        othersNotification.ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Recipient_deletes_a_notification_and_it_disappears()
    {
        var notification = NotificationSeed.UnreadMuteOfExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/notifications/{notification.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        (await context.Notifications.AnyAsync(stored => stored.Id == notification.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task User_cannot_delete_someone_elses_notification_and_it_remains()
    {
        var notification = NotificationSeed.UnreadMuteOfSecondExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/notifications/{notification.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        (await context.Notifications.AnyAsync(stored => stored.Id == notification.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task Notification_that_does_not_exist_cannot_be_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var countBefore = await CountNotificationsAsync();

        var response = await client.DeleteAsync($"/api/notifications/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await CountNotificationsAsync()).Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_a_notification_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/notifications/{NotificationSeed.UnreadMuteOfExplorer.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_all_notifications_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/notifications/read-all", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_notification()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/notifications/{NotificationSeed.UnreadMuteOfExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<int> CountUnreadNotificationsAsync()
    {
        using var context = Factory.CreateContext<NotificationsDbContext>();
        return await context.Notifications.CountAsync(stored => stored.ReadAt == null);
    }

    private async Task<int> CountNotificationsAsync()
    {
        using var context = Factory.CreateContext<NotificationsDbContext>();
        return await context.Notifications.CountAsync();
    }
}

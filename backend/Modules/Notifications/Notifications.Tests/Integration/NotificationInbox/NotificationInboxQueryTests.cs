using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Core.NotificationInbox;
using Notifications.Core.Notifications;
using Notifications.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationInbox;

public class NotificationInboxQueryTests : BaseIntegrationTest
{
    public NotificationInboxQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_sees_only_own_notifications_newest_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/notifications");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PageResult<NotificationDto>>(JsonOptions);
        body!.Items.Select(notification => notification.Id).Should().BeEquivalentTo(
            NotificationSeed.All
                .Where(notification => notification.RecipientId == WellKnownUsers.Explorer)
                .Select(notification => notification.Id));
        body.Items.Should().BeInDescendingOrder(notification => notification.CreatedAt);
        body.Items.Single(notification => notification.Id == NotificationSeed.ReadMuteOfExplorer.Id)
            .IsRead.Should().BeTrue();
    }

    [Fact]
    public async Task Unread_count_counts_only_own_unread_notifications()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/notifications/unread-count");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UnreadNotificationCountDto>(JsonOptions);
        body!.Count.Should().Be(NotificationSeed.All.Count(notification =>
            notification.RecipientId == WellKnownUsers.Explorer && notification.ReadAt is null));
    }
}

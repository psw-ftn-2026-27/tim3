using System.Net;
using FluentAssertions;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSending;

public class NotificationsHubTests : BaseIntegrationTest
{
    public NotificationsHubTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Anonymous_user_cannot_open_a_connection_for_notifications()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

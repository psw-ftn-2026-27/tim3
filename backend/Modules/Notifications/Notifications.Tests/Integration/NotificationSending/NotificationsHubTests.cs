using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSending;

public class NotificationsHubTests : BaseIntegrationTest
{
    // The SignalR client reconnects after this message only if it also carries allowReconnect.
    private const string CloseMessage = "\"type\":7";

    public NotificationsHubTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Anonymous_user_cannot_open_a_connection_for_notifications()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // The contract method has no endpoint, so the test calls it directly.
    [Fact]
    public async Task Closing_the_connections_of_a_user_closes_all_of_them_and_no_others()
    {
        using var laptop = await HubConnection.OpenAsync(Factory, WellKnownUsers.Explorer);
        using var phone = await HubConnection.OpenAsync(Factory, WellKnownUsers.Explorer);
        using var otherUser = await HubConnection.OpenAsync(Factory, WellKnownUsers.SecondExplorer);
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();

        notificationsApi.CloseConnections(WellKnownUsers.Explorer);

        (await laptop.ReceiveUntilClosedAsync()).Should().Contain(CloseMessage).And.NotContain("allowReconnect");
        (await phone.ReceiveUntilClosedAsync()).Should().Contain(CloseMessage).And.NotContain("allowReconnect");
        (await otherUser.AnswersAsync()).Should().BeTrue();
    }
}

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Core.NotificationSettings;
using Notifications.Core.Notifications;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSettings;

public class NotificationSettingsQueryTests : BaseIntegrationTest
{
    public NotificationSettingsQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_who_disabled_a_type_sees_it_disabled()
    {
        var preference = NotificationPreferenceSeed.ExplorerWithChatModerationDisabled;
        var client = Factory.CreateClientFor(preference.UserId, "explorer");

        var response = await client.GetAsync("/api/notifications/preferences");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<NotificationModuleSettingsDto>>(JsonOptions);
        body!.SelectMany(module => module.Types)
            .Single(type => type.Key == "chats.moderation")
            .Enabled.Should().BeFalse();
    }

    [Fact]
    public async Task Other_user_sees_every_registered_type_enabled_grouped_by_module()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync("/api/notifications/preferences");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<NotificationModuleSettingsDto>>(JsonOptions);
        body!.SelectMany(module => module.Types.Select(type => new { module.Module, type.Key, type.DisplayName }))
            .Should().BeEquivalentTo(NotificationTypeRegistry.All.Select(registration =>
                new { registration.Module, registration.Key, registration.DisplayName }));
        body!.SelectMany(module => module.Types).Should().OnlyContain(type => type.Enabled);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_notification_settings()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/notifications/preferences");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Notifications.Core.NotificationSettings;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSettings;

public class NotificationSettingsCommandTests : BaseIntegrationTest
{
    public NotificationSettingsCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_disables_a_type_and_the_choice_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync(
            "/api/notifications/preferences/chats.moderation", new SetTypeEnabledDto(false));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        var stored = await context.NotificationPreferences.SingleAsync(
            stored => stored.UserId == WellKnownUsers.SecondExplorer);
        stored.DisabledTypeKeys.Should().Contain("chats.moderation");
    }

    [Fact]
    public async Task User_enables_a_disabled_type_again_and_it_is_no_longer_disabled()
    {
        var preference = NotificationPreferenceSeed.ExplorerWithChatModerationDisabled;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync(
            "/api/notifications/preferences/chats.moderation", new SetTypeEnabledDto(true));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        var stored = await context.NotificationPreferences.SingleAsync(stored => stored.Id == preference.Id);
        stored.DisabledTypeKeys.Should().NotContain("chats.moderation");
    }

    [Fact]
    public async Task Type_that_is_not_registered_cannot_be_disabled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync(
            "/api/notifications/preferences/chats.unknown-event", new SetTypeEnabledDto(false));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        (await context.NotificationPreferences.AnyAsync(stored => stored.UserId == WellKnownUsers.SecondExplorer))
            .Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_disable_a_type()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(
            "/api/notifications/preferences/chats.moderation", new SetTypeEnabledDto(false));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

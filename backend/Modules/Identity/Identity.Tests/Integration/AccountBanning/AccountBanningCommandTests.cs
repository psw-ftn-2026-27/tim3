using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Core.AccountBanning;
using Identity.Core.BanHistories;
using Identity.Core.Sessions;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Identity.Tests.Integration.AccountBanning;

public sealed class AccountBanningCommandTests : BaseIntegrationTest
{
    private static readonly BanAccountDto SevenDayBan = new(BanDuration.SevenDays, "Spam in club posts");

    public AccountBanningCommandTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Ban_is_recorded_and_ends_all_sessions_of_the_user()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(BanUrl(WellKnownUsers.Explorer), SevenDayBan, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var ban = (await HistoryOfAsync(WellKnownUsers.Explorer))!.Bans.Should().ContainSingle().Subject;
        ban.Duration.Should().Be(BanDuration.SevenDays);
        ban.Reason.Should().Be(SevenDayBan.Reason);
        ban.BannedBy.Should().Be(WellKnownUsers.Administrator);
        ban.BannedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        (await EndReasonsOfSessionsAsync(WellKnownUsers.Explorer)).Should().OnlyContain(reason => reason == SessionEndReason.Banned);
        (await EndReasonsOfSessionsAsync(WellKnownUsers.SecondExplorer)).Should().OnlyContain(reason => reason == null);
    }

    [Fact]
    public async Task Ban_of_an_administrator_is_rejected_and_not_recorded()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(BanUrl(WellKnownUsers.Administrator), SevenDayBan, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HistoryOfAsync(WellKnownUsers.Administrator)).Should().BeNull();
    }

    [Fact]
    public async Task Ban_closes_the_open_connections_of_the_user()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var closedBefore = Factory.Notifications.ClosedConnections.ToList();

        var response = await client.PostAsJsonAsync(BanUrl(WellKnownUsers.Explorer), SevenDayBan, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Notifications.ClosedConnections.Should().Equal([.. closedBefore, WellKnownUsers.Explorer]);
    }

    // The status code is left open: what is promised is that the ban is already saved by then.
    [Fact]
    public async Task Ban_is_in_force_even_when_the_connections_cannot_be_closed()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        await client.PostAsJsonAsync(BanUrl(FakeNotificationsApi.UnreachableUser), SevenDayBan, JsonOptions);

        (await HistoryOfAsync(FakeNotificationsApi.UnreachableUser))!.Bans.Should().ContainSingle();
        (await EndReasonsOfSessionsAsync(FakeNotificationsApi.UnreachableUser)).Should().OnlyContain(reason => reason == SessionEndReason.Banned);
    }

    [Fact]
    public async Task Rejected_ban_closes_no_connections()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var closedBefore = Factory.Notifications.ClosedConnections.ToList();

        var response = await client.PostAsJsonAsync(BanUrl(WellKnownUsers.Administrator), SevenDayBan, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Factory.Notifications.ClosedConnections.Should().Equal(closedBefore);
    }

    [Fact]
    public async Task Ban_without_a_chosen_duration_is_rejected_and_not_recorded()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(BanUrl(WellKnownUsers.Explorer), new { SevenDayBan.Reason }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HistoryOfAsync(WellKnownUsers.Explorer)).Should().BeNull();
    }

    [Fact]
    public async Task Account_that_does_not_exist_cannot_be_banned()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownUserId = Guid.NewGuid();

        var response = await client.PostAsJsonAsync(BanUrl(unknownUserId), SevenDayBan, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await HistoryOfAsync(unknownUserId)).Should().BeNull();
    }

    [Fact]
    public async Task Lift_of_a_ban_is_recorded()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(LiftUrl(WellKnownUsers.ThirdExplorer), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var ban = (await HistoryOfAsync(WellKnownUsers.ThirdExplorer))!.Bans.Should().ContainSingle().Subject;
        ban.Id.Should().Be(BanHistorySeed.ThirdExplorerBannedPermanently.Bans.Single().Id);
        ban.LiftedBy.Should().Be(WellKnownUsers.Administrator);
        ban.LiftedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Ban_that_has_expired_cannot_be_lifted()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(LiftUrl(WellKnownUsers.FourthExplorer), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HistoryOfAsync(WellKnownUsers.FourthExplorer))!.Bans.Should().OnlyContain(ban => ban.LiftedAt == null);
    }

    [Fact]
    public async Task Visitor_cannot_ban_an_account()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(BanUrl(WellKnownUsers.Explorer), SevenDayBan, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_ban_an_account()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsJsonAsync(BanUrl(WellKnownUsers.Explorer), SevenDayBan, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Visitor_cannot_lift_a_ban()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsync(LiftUrl(WellKnownUsers.ThirdExplorer), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_lift_a_ban()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync(LiftUrl(WellKnownUsers.ThirdExplorer), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string BanUrl(Guid userId)
    {
        return $"/api/identity/accounts/{userId}/ban";
    }

    private static string LiftUrl(Guid userId)
    {
        return $"/api/identity/accounts/{userId}/lift-ban";
    }

    private async Task<BanHistory?> HistoryOfAsync(Guid userId)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.BanHistories.Include(history => history.Bans)
            .SingleOrDefaultAsync(history => history.UserId == userId);
    }

    private async Task<List<SessionEndReason?>> EndReasonsOfSessionsAsync(Guid userId)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.Sessions.Where(session => session.UserId == userId)
            .Select(session => session.EndReason).ToListAsync();
    }
}

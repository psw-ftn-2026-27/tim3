using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Core.AccountBanning;
using Identity.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Identity.Tests.Integration.AccountBanning;

public sealed class AccountBanningQueryTests : BaseIntegrationTest
{
    private const string AccountsUrl = "/api/identity/accounts";

    public AccountBanningQueryTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_which_accounts_are_banned_now_and_until_when()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var activeBan = BanHistorySeed.UnconfirmedExplorerBannedAgainAfterLift.ActiveBanAt(DateTime.UtcNow)!;

        var page = await client.GetFromJsonAsync<PageResult<AccountSummaryDto>>(AccountsUrl, JsonOptions);

        page!.Items.Should().Contain(new AccountSummaryDto(WellKnownUsers.Explorer, "explorer", false, null));
        page.Items.Should().Contain(new AccountSummaryDto(WellKnownUsers.FourthExplorer, "fourth.explorer", false, null));
        page.Items.Should().Contain(new AccountSummaryDto(WellKnownUsers.ThirdExplorer, "third.explorer", true, null));
        var banned = page.Items.Single(account => account.UserId == WellKnownUsers.UnconfirmedExplorer);
        banned.IsBanned.Should().BeTrue();
        banned.BannedUntil.Should().BeCloseTo(activeBan.BannedUntil!.Value, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Administrator_finds_accounts_by_a_part_of_the_display_name_page_by_page()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var page = await client.GetFromJsonAsync<PageResult<AccountSummaryDto>>(
            $"{AccountsUrl}?text=%20.eXpLoReR%20&page=2&pageSize=1", JsonOptions);

        page!.Items.Should().ContainSingle().Which.UserId.Should().Be(WellKnownUsers.SecondExplorer);
        page.TotalCount.Should().BeGreaterThan(page.Items.Count);
    }

    [Fact]
    public async Task Administrator_sees_all_earlier_decisions_about_an_account()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var history = BanHistorySeed.UnconfirmedExplorerBannedAgainAfterLift;

        var account = await client.GetFromJsonAsync<AccountDetailsDto>($"{AccountsUrl}/{history.UserId}", JsonOptions);

        account!.IsBanned.Should().BeTrue();
        account.IsAdministrator.Should().BeFalse();
        account.Bans.Select(ban => ban.Id).Should().Equal(
            history.Bans.OrderByDescending(ban => ban.BannedAt).Select(ban => ban.Id));
        var lifted = account.Bans.Last();
        lifted.Reason.Should().Be("Spam");
        lifted.BannedBy.Should().Be("administrator");
        lifted.LiftedBy.Should().Be("administrator");
        lifted.LiftedAt.Should().NotBeNull();
        account.Bans.First().LiftedBy.Should().BeNull();
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("explorer", HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_sees_the_accounts(string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.GetAsync(AccountsUrl);

        response.StatusCode.Should().Be(expected);
    }
}

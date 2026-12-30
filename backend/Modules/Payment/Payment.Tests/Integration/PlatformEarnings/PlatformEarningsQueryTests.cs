using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.PlatformEarnings;
using Payment.Domain.Subscriptions;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PlatformEarnings;

public sealed class PlatformEarningsQueryTests : BaseIntegrationTest
{
    private const string EarningsUrl = "/api/payment/platform-earnings";

    public PlatformEarningsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_the_platforms_earnings_from_the_seeded_sales_rare_months_and_payouts()
    {
        Factory.Reseed<PaymentDbContext>(
            [.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers, .. SaleEarningsSeed.All, .. EpicEarningsSeed.All]);
        var sales = SaleEarningsSeed.CityWalkPurchase.Sales.Concat(SaleEarningsSeed.BundlePurchase.Sales);
        var rare = SubscriptionSeed.All.OfType<Subscription>()
            .SelectMany(subscription => subscription.Periods)
            .Where(period => period.Tier == SubscriptionTier.Rare);
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var earnings = await client.GetFromJsonAsync<PlatformEarningsDto>(EarningsUrl, JsonOptions);

        earnings!.PurchaseCommissionInEc.Should().Be(sales.Sum(sale => sale.Split.PlatformShareInEc));
        earnings.RareSubscriptionsInEc.Should().Be(rare.Sum(period => period.PaidInEc));
        earnings.EpicCommissionInEc.Should().Be(EpicEarningsSeed.Payout.PlatformShareInEc);
        earnings.EpicWithoutPayoutInEc.Should().Be(0);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("explorer", HttpStatusCode.Forbidden)]
    public async Task Only_administrators_can_see_the_platforms_earnings(string? role, HttpStatusCode expected)
    {
        using var client = role is null
            ? Factory.CreateClient()
            : Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.GetAsync(EarningsUrl);

        response.StatusCode.Should().Be(expected);
    }
}

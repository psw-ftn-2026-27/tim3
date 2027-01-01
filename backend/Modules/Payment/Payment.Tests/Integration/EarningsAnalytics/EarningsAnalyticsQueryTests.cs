using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.EarningsAnalytics;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.EarningsAnalytics;

public class EarningsAnalyticsQueryTests : BaseIntegrationTest
{
    private const string AnalyticsUrl = "/api/payment/earnings";

    public EarningsAnalyticsQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task Author_sees_their_tried_tour_and_their_untried_tour_with_a_trial_but_not_tours_of_another_author()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var earnings = await client.GetFromJsonAsync<EarningsDto>(AnalyticsUrl, JsonOptions);

        var tourIds = earnings!.Trials.Tours.Select(tour => tour.TourId).ToList();
        tourIds.Should().Contain([ProductSeed.OtherAuthorRiverWalk.TourId, ProductSeed.OtherAuthorLakeWalkWithUntriedTrial.TourId]);
        tourIds.Should().NotContain(TrialSeed.ExplorerExpiredTrialOfCityWalkWithoutOffer.TourId);
    }

    [Fact]
    public async Task Author_sees_the_earnings_of_their_tour_and_bundle_but_not_the_epic_earnings_of_another_author()
    {
        Factory.Reseed<PaymentDbContext>(
            [.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers, .. SaleEarningsSeed.All, .. EpicEarningsSeed.All]);
        var sales = SaleEarningsSeed.CityWalkPurchase.Sales.Concat(SaleEarningsSeed.BundlePurchase.Sales).ToList();
        using var client = Factory.CreateClientFor(SaleEarningsSeed.AuthorWallet.UserId, "explorer");

        var earnings = await client.GetFromJsonAsync<EarningsDto>(AnalyticsUrl, JsonOptions);

        earnings!.TotalInEc.Should().Be(sales.Sum(sale => sale.Split.AuthorShareInEc));
        earnings.SaleCount.Should().Be(sales.Count);
        earnings.EpicSubscriptionsInEc.Should().Be(0);
        earnings.Products.Select(row => row.ProductId).Should().BeEquivalentTo(sales.Select(sale => sale.ProductId));
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_see_their_earnings(string? role, HttpStatusCode expected)
    {
        using var client = role is null
            ? Factory.CreateClient()
            : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        var response = await client.GetAsync(AnalyticsUrl);

        response.StatusCode.Should().Be(expected);
    }
}

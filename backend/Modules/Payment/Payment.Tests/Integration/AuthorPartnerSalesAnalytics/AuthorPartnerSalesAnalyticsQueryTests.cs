using System.Net;
using System.Text.Json;
using FluentAssertions;
using Payment.Application.AuthorPartnerSalesAnalytics;
using Payment.Domain.PartnerSales;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.AuthorPartnerSalesAnalytics;

public sealed class AuthorPartnerSalesAnalyticsQueryTests : BaseIntegrationTest
{
    private static readonly DateOnly FirstDay = DateOnly.FromDateTime(PartnerSaleSeed.MuseumAtStartOfPeriod.PurchasedAt);
    private static readonly DateOnly LastDay = DateOnly.FromDateTime(PartnerSaleSeed.MuseumAtEndOfPeriod.PurchasedAt);

    public AuthorPartnerSalesAnalyticsQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>(
        [
            .. ProductSeed.All, .. PartnerCampaignSeed.ForPartnerSalesAnalytics,
            PartnerCollectionSeed.HistoricalRecommendations,
            .. TourPurchaseTokenSeed.ForPartnerSalesAnalytics, .. PartnerSaleSeed.All
        ]);
    }

    [Fact]
    public async Task Both_utc_calendar_days_include_sales_from_a_finished_campaign()
    {
        var campaign = PartnerCampaignSeed.AnalyticsMuseum;
        using var author = Factory.CreateClientFor(campaign.AuthorId, "explorer");
        var expectedSales = new[] { PartnerSaleSeed.MuseumAtStartOfPeriod, PartnerSaleSeed.MuseumAtEndOfPeriod };

        var response = await author.GetAsync(AnalyticsUrl(campaign.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = JsonSerializer.Deserialize<AuthorPartnerSalesAnalyticsDto>(
            await response.Content.ReadAsStringAsync(), JsonOptions)!;
        AssertTotals(report, expectedSales);
        report.Daily.Should().Equal(
            new PartnerSalesDayDto(FirstDay, expectedSales[0].FinalPriceInEc, expectedSales[0].CommissionInEc),
            new PartnerSalesDayDto(FirstDay.AddDays(1), 0, 0),
            new PartnerSalesDayDto(LastDay, expectedSales[1].FinalPriceInEc, expectedSales[1].CommissionInEc));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("city")]
    [InlineData("river")]
    public async Task An_author_can_only_report_sales_for_their_own_campaigns(string? filter)
    {
        var campaignId = filter switch
        {
            "city" => PartnerCampaignSeed.AnalyticsCity.Id,
            "river" => PartnerCampaignSeed.AnalyticsRiver.Id,
            _ => (Guid?)null
        };
        using var author = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await author.GetAsync(AnalyticsUrl(campaignId));

        if (filter == "river")
        {
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            return;
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        var report = JsonSerializer.Deserialize<AuthorPartnerSalesAnalyticsDto>(json, JsonOptions)!;
        PartnerSale[] expectedSales = filter == "city"
            ? [PartnerSaleSeed.CityInPeriod]
            : [PartnerSaleSeed.MuseumAtStartOfPeriod, PartnerSaleSeed.MuseumAtEndOfPeriod, PartnerSaleSeed.CityInPeriod];
        AssertTotals(report, expectedSales);
        using var body = JsonDocument.Parse(json);
        body.RootElement.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo(
            ["soldTourCount", "distinctBuyerCount", "salesInEc", "averageSaleInEc", "commissionInEc",
                "salesAfterCommissionInEc", "daily"]);
        foreach (var day in body.RootElement.GetProperty("daily").EnumerateArray())
        {
            day.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo(
                ["date", "salesInEc", "commissionInEc"]);
        }
    }

    private static string AnalyticsUrl(Guid? campaignId) =>
        $"/api/payment/partner-campaigns/analytics?from={FirstDay:yyyy-MM-dd}&to={LastDay:yyyy-MM-dd}"
        + (campaignId is Guid selectedCampaign ? $"&campaignId={selectedCampaign}" : "");

    private static void AssertTotals(AuthorPartnerSalesAnalyticsDto report, PartnerSale[] expectedSales)
    {
        report.SoldTourCount.Should().Be(expectedSales.Length);
        report.DistinctBuyerCount.Should().Be(expectedSales.Select(sale => sale.BuyerId).Distinct().Count());
        report.SalesInEc.Should().Be(expectedSales.Sum(sale => sale.FinalPriceInEc));
        report.CommissionInEc.Should().Be(expectedSales.Sum(sale => sale.CommissionInEc));
    }
}

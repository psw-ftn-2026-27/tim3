using System.Net;
using System.Text.Json;
using FluentAssertions;
using Payment.Application.PartnerPerformanceAnalytics;
using Payment.Domain.PartnerCollections;
using Payment.Domain.PartnerSales;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.PartnerPerformanceAnalytics;

public sealed class PartnerPerformanceAnalyticsQueryTests : BaseIntegrationTest
{
    private static readonly DateOnly FirstDay = DateOnly.FromDateTime(PartnerSaleSeed.MuseumAtStartOfPeriod.PurchasedAt);
    private static readonly DateOnly LastDay = DateOnly.FromDateTime(PartnerSaleSeed.MuseumAtEndOfPeriod.PurchasedAt);
    private static readonly PartnerCollection PrimaryCollection = PartnerCollectionSeed.HistoricalRecommendations;
    private static readonly PartnerCollection WithdrawnCollection = PartnerCollectionSeed.WithdrawnHistoricCity.Collection;
    private static readonly PartnerCollection OtherPartnersCollection = PartnerCollectionSeed.OtherPartnersHistoricalRiver;
    private static readonly PartnerSale[] ActiveCollectionSales =
        [PartnerSaleSeed.MuseumAtStartOfPeriod, PartnerSaleSeed.MuseumAtEndOfPeriod];
    private static readonly PartnerSale[] OwnSalesInPeriod =
        [.. ActiveCollectionSales, PartnerCollectionSeed.WithdrawnHistoricCity.PriorSale];

    public PartnerPerformanceAnalyticsQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>(
        [
            .. ProductSeed.All, .. PartnerCampaignSeed.ForPartnerSalesAnalytics,
            PrimaryCollection, WithdrawnCollection, OtherPartnersCollection, PartnerCollectionSeed.EmptyDraft,
            .. TourPurchaseTokenSeed.ForPartnerSalesAnalytics,
            .. OwnSalesInPeriod, PartnerSaleSeed.MuseumBeforePeriod, PartnerSaleSeed.CityAfterPeriod,
            PartnerSaleSeed.OtherPartnersRiverInPeriod
        ]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Paginated_collections_preserve_full_totals_and_withdrawn_history(int page)
    {
        using var partner = Factory.CreateClientFor(PrimaryCollection.PartnerId, "explorer");
        var expected = page == 1
            ? RowFor(WithdrawnCollection, [PartnerCollectionSeed.WithdrawnHistoricCity.PriorSale])
            : RowFor(PrimaryCollection, ActiveCollectionSales);

        var response = await partner.GetAsync(AnalyticsUrl(FirstDay, LastDay, page: page, pageSize: 1));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = JsonSerializer.Deserialize<PartnerPerformanceDto>(await response.Content.ReadAsStringAsync(), JsonOptions)!;
        AssertTotals(report, OwnSalesInPeriod);
        report.Collections.TotalCount.Should().Be(OwnSalesInPeriod.Select(sale => sale.CollectionId).Distinct().Count());
        report.Collections.Items.Should().Equal(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("own")]
    [InlineData("other")]
    public async Task The_filter_and_unfiltered_report_only_reveal_the_partners_own_sales(string? filter)
    {
        using var partner = Factory.CreateClientFor(PrimaryCollection.PartnerId, "explorer");
        var selectedId = filter switch
        {
            "own" => WithdrawnCollection.Id,
            "other" => OtherPartnersCollection.Id,
            _ => (Guid?)null
        };

        var response = await partner.GetAsync(AnalyticsUrl(FirstDay, LastDay, collectionId: selectedId));

        if (filter == "other")
        {
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            return;
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        var report = JsonSerializer.Deserialize<PartnerPerformanceDto>(json, JsonOptions)!;
        var expectedSales = filter == "own" ? [PartnerCollectionSeed.WithdrawnHistoricCity.PriorSale] : OwnSalesInPeriod;
        AssertTotals(report, expectedSales);
        report.Collections.Items.Select(row => row.CollectionId)
            .Should().BeEquivalentTo(expectedSales.Select(sale => sale.CollectionId).Distinct());
        using var body = JsonDocument.Parse(json);
        body.RootElement.EnumerateObject().Select(property => property.Name)
            .Should().BeEquivalentTo(["soldTourCount", "commissionInEc", "collections"]);
        foreach (var row in body.RootElement.GetProperty("collections").GetProperty("items").EnumerateArray())
        {
            row.EnumerateObject().Select(property => property.Name)
                .Should().BeEquivalentTo(["collectionId", "name", "soldTourCount", "commissionInEc"]);
        }
    }

    [Fact]
    public async Task A_period_without_sales_has_zero_totals_and_no_collection_rows()
    {
        using var partner = Factory.CreateClientFor(PrimaryCollection.PartnerId, "explorer");
        var emptyDay = LastDay.AddDays(2);

        var response = await partner.GetAsync(AnalyticsUrl(emptyDay, emptyDay));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = JsonSerializer.Deserialize<PartnerPerformanceDto>(await response.Content.ReadAsStringAsync(), JsonOptions)!;
        AssertTotals(report, []);
        report.Collections.TotalCount.Should().Be(0);
        report.Collections.Items.Should().BeEmpty();
    }

    private static string AnalyticsUrl(DateOnly from, DateOnly to, int page = 1, int pageSize = 20, Guid? collectionId = null) =>
        $"/api/payment/partner-collections/analytics?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}&pageSize={pageSize}"
        + (collectionId is Guid selectedCollection ? $"&collectionId={selectedCollection}" : "");

    private static PartnerCollectionPerformanceDto RowFor(PartnerCollection collection, PartnerSale[] sales) =>
        new(collection.Id, collection.Name, sales.Length, sales.Sum(sale => (long)sale.CommissionInEc));

    private static void AssertTotals(PartnerPerformanceDto report, PartnerSale[] expectedSales)
    {
        report.SoldTourCount.Should().Be(expectedSales.Length);
        report.CommissionInEc.Should().Be(expectedSales.Sum(sale => (long)sale.CommissionInEc));
    }
}

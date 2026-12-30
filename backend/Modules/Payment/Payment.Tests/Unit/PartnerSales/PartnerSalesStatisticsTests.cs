using FluentAssertions;
using Payment.Domain.PartnerCampaigns;
using Payment.Domain.PartnerCollections;
using Payment.Domain.PartnerSales;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchases;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.PartnerSales;

public sealed class PartnerSalesStatisticsTests
{
    private static readonly DateOnly FirstDay = new(2026, 9, 1);
    private static readonly DateOnly LastDay = FirstDay.AddDays(2);

    private readonly PartnerSalesStatistics _statistics = new();

    [Fact]
    public void A_period_of_366_calendar_days_is_allowed()
    {
        var firstDay = new DateOnly(2024, 1, 1);
        var lastDay = new DateOnly(2024, 12, 31);

        var (start, endExclusive) = PartnerSalesStatistics.GetUtcBounds(firstDay, lastDay);

        start.Should().Be(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        endExclusive.Should().Be(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void A_period_of_367_calendar_days_is_rejected()
    {
        var firstDay = new DateOnly(2024, 1, 1);
        var lastDay = new DateOnly(2025, 1, 1);

        Action query = () => PartnerSalesStatistics.GetUtcBounds(firstDay, lastDay);

        query.Should().Throw<DomainException>();
    }

    [Fact]
    public void Report_counts_repeat_buyers_once_and_fills_a_day_without_sales()
    {
        var (start, endExclusive) = PartnerSalesStatistics.GetUtcBounds(FirstDay, LastDay);
        var sales = SalesFromTwoBuyers(start);

        var report = _statistics.AnalyzeForAuthor(sales, start, endExclusive);

        report.Summary.Should().Be(new PartnerSalesSummary(3, 27));
        report.DistinctBuyerCount.Should().Be(2);
        report.SalesInEc.Should().Be(181);
        report.AverageSaleInEc.Should().Be(181m / 3);
        report.SalesAfterCommissionInEc.Should().Be(154);
        report.Daily.Should().Equal(
            new PartnerSalesDay(FirstDay, 81, 12),
            new PartnerSalesDay(FirstDay.AddDays(1), 0, 0),
            new PartnerSalesDay(LastDay, 100, 15));
    }

    [Fact]
    public void A_period_without_sales_has_zero_totals_and_zero_values_on_each_day()
    {
        var (start, endExclusive) = PartnerSalesStatistics.GetUtcBounds(FirstDay, LastDay);

        var report = _statistics.AnalyzeForAuthor([], start, endExclusive);

        report.Summary.Should().Be(new PartnerSalesSummary(0, 0));
        report.DistinctBuyerCount.Should().Be(0);
        report.SalesInEc.Should().Be(0);
        report.AverageSaleInEc.Should().Be(0);
        report.SalesAfterCommissionInEc.Should().Be(0);
        report.Daily.Should().Equal(
            new PartnerSalesDay(FirstDay, 0, 0),
            new PartnerSalesDay(FirstDay.AddDays(1), 0, 0),
            new PartnerSalesDay(LastDay, 0, 0));
    }

    private static PartnerSale[] SalesFromTwoBuyers(DateTime start)
    {
        var author = Guid.NewGuid();
        var buyer = Guid.NewGuid();
        var museum = new Product(Guid.NewGuid(), "Museum walk", author, 100);
        var river = new Product(Guid.NewGuid(), "River walk", author, 100);
        var campaign = new PartnerCampaign(author, "City walks", new CampaignPeriod(FirstDay, LastDay),
            new CommissionRate(15), [museum.Id, river.Id], start);
        var collection = new PartnerCollection(Guid.NewGuid(), "City recommendations", "Walks to discover the city.");
        var selection = new PartnerRecommendationSelection();
        selection.AddRecommendation(collection, museum, campaign, true, start);
        selection.AddRecommendation(collection, river, campaign, true, start);
        collection.Publish();
        var referral = new PartnerReferral(collection.PartnerId, collection.Id, campaign.Id);
        var eligibility = new PartnerSaleEligibility();

        return
        [
            eligibility.Record(new ReferredTourPurchase(new TourPurchaseToken(buyer, museum.TourId, start),
                museum.Id, author, referral, 80), collection, campaign)!,
            eligibility.Record(new ReferredTourPurchase(new TourPurchaseToken(buyer, river.TourId, start.AddHours(1)),
                river.Id, author, referral, 1), collection, campaign)!,
            eligibility.Record(new ReferredTourPurchase(new TourPurchaseToken(Guid.NewGuid(), museum.TourId, start.AddDays(2)),
                museum.Id, author, referral, 100), collection, campaign)!
        ];
    }
}

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Payment.Contracts;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration;

// Other modules reach Payment only through IPaymentApi, so the contract is tested the way
// they call it: resolved from the host's container, one call per test.
public class PaymentApiTests : BaseIntegrationTest
{
    public PaymentApiTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>(SalesSeed.All);
    }

    // The bundle costs 30 EC, 24 EC after the coupon, of which a gift card pays 10 EC.
    [Fact]
    public async Task Revenue_is_the_discounted_price_without_deposits_and_gift_card_purchases_and_bundle_tours_count_as_sold()
    {
        var day = DateOnly.FromDateTime(SalesSeed.Day);
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var sales = await paymentApi.GetDailySalesAsync(day, day);

        sales.Should().Equal(new DailySales(day, RevenueInEc: 24, SoldTours: 2));
    }

    [Fact]
    public async Task Another_module_gets_the_purchases_of_a_period_with_the_tours_of_a_bundle_and_without_the_day_before()
    {
        var day = DateOnly.FromDateTime(SalesSeed.Day);
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var purchases = await paymentApi.GetTourPurchasesAsync(day, day);

        purchases.Should().BeEquivalentTo(SalesSeed.ToursFromTheBundle.Select(token =>
            new TourPurchase(token.BuyerId, token.TourId, token.PurchasedAt)));
    }

    // City walk costs 25 EC, 20 EC after the coupon, of which a gift card pays 10 EC.
    [Fact]
    public async Task Revenue_of_a_tour_is_its_own_discounted_price_and_a_bundle_purchase_counts_only_as_a_sale()
    {
        Factory.Reseed<PaymentDbContext>([.. SalesSeed.All, .. TourSalesSeed.All]);
        var day = DateOnly.FromDateTime(SalesSeed.Day);
        var cityWalkId = ProductSeed.CityWalk.TourId;
        var museumWalkId = ProductSeed.MuseumWalk.TourId;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var sales = await paymentApi.GetTourSalesAsync([cityWalkId, museumWalkId], day, day);

        sales.Should().BeEquivalentTo([
            new TourSales(cityWalkId, RevenueInEc: 20, SoldTours: 2),
            new TourSales(museumWalkId, RevenueInEc: 0, SoldTours: 1)]);
    }

    [Fact]
    public async Task An_epic_subscriber_has_full_access_to_a_tour_they_did_not_buy()
    {
        Factory.Reseed<PaymentDbContext>([.. SubscriptionPricesSeed.All, .. SubscriptionSeed.All]);
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var access = await paymentApi.GetTourAccessAsync(SubscriptionSeed.EpicSubscriberId, ProductSeed.CityWalk.TourId);

        access.Level.Should().Be(TourAccessLevel.Full);
    }

    [Fact]
    public async Task Revenue_of_a_tour_can_be_higher_than_any_single_price()
    {
        Factory.Reseed<PaymentDbContext>(HighRevenueSeed.All);
        var day = DateOnly.FromDateTime(HighRevenueSeed.Day);
        var tourId = HighRevenueSeed.Expedition.TourId;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var sales = await paymentApi.GetTourSalesAsync([tourId], day, day);

        sales.Should().Equal(new TourSales(tourId, RevenueInEc: 2 * (long)HighRevenueSeed.Expedition.PriceInEc, SoldTours: 2));
    }
}

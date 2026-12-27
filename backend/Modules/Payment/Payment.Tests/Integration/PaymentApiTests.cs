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
}

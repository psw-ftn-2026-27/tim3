using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Contracts;
using Payment.Domain.Bundles;
using Payment.Domain.Products;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Integration.TourOffering;

public class BundleWithdrawalTests : BaseIntegrationTest
{
    public BundleWithdrawalTests(PaymentApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Withdrawing_a_tour_archives_linked_published_bundles_and_keeps_existing_tour_access()
    {
        Seed(BundleSeed.Offers);
        using var scope = Factory.Services.CreateScope();
        var offering = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        await offering.ArchiveBundlesContainingTourAsync(ProductSeed.CityWalk.TourId);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var status = await context.Bundles.ToDictionaryAsync(bundle => bundle.Id, bundle => bundle.Status);
        status[BundleSeed.PublishedCityAndMuseum.Id].Should().Be(BundleStatus.Archived);
        status[BundleSeed.PublishedCityAndFree.Id].Should().Be(BundleStatus.Archived);
        status[BundleSeed.PublishedMuseumAndFree.Id].Should().Be(BundleStatus.Published);
        status[BundleSeed.Draft.Id].Should().Be(BundleStatus.Draft);
        status[BundleSeed.Archived.Id].Should().Be(BundleStatus.Archived);
        var offers = await context.Products.Where(product => product.BundleId != null)
            .ToDictionaryAsync(product => product.Id, product => product.IsWithdrawn);
        offers[BundleSeed.CityAndMuseumOffer.Id].Should().BeTrue();
        offers[BundleSeed.CityAndFreeOffer.Id].Should().BeTrue();
        offers[BundleSeed.MuseumAndFreeOffer.Id].Should().BeFalse();
        (await context.TourPurchaseTokens.ToListAsync()).Should().BeEquivalentTo(TourPurchaseTokenSeed.All);
        (await context.BundlePurchases.ToListAsync()).Should().BeEquivalentTo(BundlePurchaseSeed.All);
    }

    [Fact]
    public async Task Repeating_withdrawal_does_not_change_already_archived_bundles()
    {
        Seed(BundleSeed.Offers);
        using var scope = Factory.Services.CreateScope();
        var offering = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        await offering.ArchiveBundlesContainingTourAsync(ProductSeed.ArchivedWalk.TourId);

        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.ToListAsync()).Should().BeEquivalentTo(BundleSeed.All);
        var offers = await context.Products.Where(product => product.BundleId != null).ToListAsync();
        offers.Should().BeEquivalentTo(BundleSeed.Offers);
    }

    [Fact]
    public async Task A_missing_bundle_offer_prevents_partial_withdrawal()
    {
        var offers = BundleSeed.Offers.Where(offer => offer.Id != BundleSeed.CityAndFreeOffer.Id).ToArray();
        Seed(offers);
        using var scope = Factory.Services.CreateScope();
        var payment = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var withdraw = () => payment.ArchiveBundlesContainingTourAsync(ProductSeed.CityWalk.TourId);

        await withdraw.Should().ThrowAsync<NotFoundException>();
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.ToListAsync()).Should().BeEquivalentTo(BundleSeed.All);
        (await context.Products.Where(product => product.BundleId != null).ToListAsync())
            .Should().BeEquivalentTo(offers);
    }

    private void Seed(Product[] offers)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. BundleSeed.All, .. offers, .. BundlePurchaseSeed.All]);
    }
}

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.TourOffering;
using Payment.Domain.Bundles;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.TourOffering;

public class BundleWithdrawalTests : BaseIntegrationTest
{
    public BundleWithdrawalTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers]);
    }

    [Fact]
    public async Task Withdrawing_a_tour_archives_linked_published_bundles_and_keeps_existing_tour_access()
    {
        using var scope = Factory.Services.CreateScope();
        var offering = scope.ServiceProvider.GetRequiredService<TourOfferingService>();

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
    }

    [Fact]
    public async Task Repeating_withdrawal_does_not_change_already_archived_bundles()
    {
        using var scope = Factory.Services.CreateScope();
        var offering = scope.ServiceProvider.GetRequiredService<TourOfferingService>();

        await offering.ArchiveBundlesContainingTourAsync(ProductSeed.ArchivedWalk.TourId);

        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.ToListAsync()).Should().BeEquivalentTo(BundleSeed.All);
        var offers = await context.Products.Where(product => product.BundleId != null).ToListAsync();
        offers.Should().BeEquivalentTo(BundleSeed.Offers);
    }
}

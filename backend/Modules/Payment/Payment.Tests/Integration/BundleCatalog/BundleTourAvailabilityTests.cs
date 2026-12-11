using System.Net;
using System.Net.Http.Json;
using Exploration.Domain.Tours;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.Bundles;
using Payment.Application.ShoppingCart;
using Payment.Domain.Bundles;
using Payment.Domain.Products;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.BundleCatalog;

public class BundleTourAvailabilityTests : BaseIntegrationTest
{
    private const string CatalogUrl = "/api/payment/bundles";
    private const string CartUrl = "/api/payment/cart";
    private static readonly Guid Buyer = WellKnownUsers.FourthExplorer;

    public BundleTourAvailabilityTests(PaymentApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public async Task Visible_bundles_require_available_tours_and_a_published_offer(
        bool tourReactivated, bool bundleArchived, bool canBuy)
    {
        var (bundle, _) = SeedOffer(tourReactivated, bundleArchived);
        using var client = Factory.CreateClientFor(Buyer, "explorer");

        var catalog = await client.GetFromJsonAsync<PageResult<BundleSummaryDto>>(CatalogUrl, JsonOptions);

        catalog!.Items.Any(item => item.Id == bundle.Id).Should().Be(canBuy);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var stored = await context.Bundles.SingleAsync(item => item.Id == bundle.Id);
        stored.Status.Should().Be(bundleArchived ? BundleStatus.Archived : BundleStatus.Published);
    }

    [Theory]
    [InlineData(false, false, HttpStatusCode.NotFound)]
    [InlineData(true, false, HttpStatusCode.OK)]
    [InlineData(true, true, HttpStatusCode.NotFound)]
    public async Task A_bundle_preview_requires_available_tours_and_a_published_offer(
        bool tourReactivated, bool bundleArchived, HttpStatusCode status)
    {
        var (bundle, _) = SeedOffer(tourReactivated, bundleArchived);
        using var client = Factory.CreateClientFor(Buyer, "explorer");

        using var response = await client.GetAsync($"{CatalogUrl}/{bundle.Id}");

        response.StatusCode.Should().Be(status);
    }

    [Theory]
    [InlineData(false, false, HttpStatusCode.BadRequest)]
    [InlineData(true, false, HttpStatusCode.NoContent)]
    [InlineData(true, true, HttpStatusCode.BadRequest)]
    public async Task Adding_a_bundle_to_the_cart_requires_available_tours_and_a_published_offer(
        bool tourReactivated, bool bundleArchived, HttpStatusCode status)
    {
        var (_, offer) = SeedOffer(tourReactivated, bundleArchived);
        using var client = Factory.CreateClientFor(Buyer, "explorer");

        using var response = await client.PostAsync($"{CartUrl}/items/products/{offer.Id}", null);

        response.StatusCode.Should().Be(status);
    }

    [Theory]
    [InlineData(false, false, HttpStatusCode.BadRequest)]
    [InlineData(true, false, HttpStatusCode.NoContent)]
    [InlineData(true, true, HttpStatusCode.BadRequest)]
    public async Task Checkout_rechecks_tours_and_can_buy_a_published_bundle_after_reactivation(
        bool tourReactivated, bool bundleArchived, HttpStatusCode status)
    {
        var (bundle, _) = SeedOffer(tourReactivated, bundleArchived, inCart: true);
        using var client = Factory.CreateClientFor(Buyer, "explorer");
        var cart = await client.GetFromJsonAsync<ShoppingCartDto>(CartUrl, JsonOptions);
        var confirmation = new CheckoutDto(cart!.TotalFromWalletInEc, cart.Confirmation);

        using var response = await client.PostAsJsonAsync($"{CartUrl}/checkout", confirmation);

        response.StatusCode.Should().Be(status);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var purchased = await context.BundlePurchases.AnyAsync(purchase => purchase.BundleId == bundle.Id);
        purchased.Should().Be(status == HttpStatusCode.NoContent);
    }

    private (Bundle Bundle, Product Offer) SeedOffer(bool reactivateTour, bool archiveBundle, bool inCart = false)
    {
        var first = PublishedTour("City tour");
        var second = PublishedTour("Museum tour");
        Product[] products = [new(first.Id, first.Name, first.AuthorId, 20), new(second.Id, second.Name, second.AuthorId, 20)];
        var bundle = new Bundle(first.AuthorId, "Tour pair", "Two city tours.", 30, products);
        bundle.Publish(products, new HashSet<Guid> { first.Id, second.Id });
        var offer = Product.ForBundle(bundle.Id, bundle.Name, bundle.AuthorId, bundle.PriceInEc);

        first.Archive();
        if (reactivateTour)
        {
            first.Reactivate();
        }

        if (archiveBundle)
        {
            bundle.Archive();
            offer.WithdrawFromSale();
        }

        var cart = new Cart(Buyer);
        if (inCart)
        {
            cart.AddItem(offer);
        }

        Factory.Reseed<DbContext>([first, second]);
        Factory.Reseed<PaymentDbContext>([.. products, bundle, offer, WalletSeed.ExplorerWalletWithDeposit, cart]);
        return (bundle, offer);
    }

    private static Tour PublishedTour(string name)
    {
        var tour = new Tour(WellKnownUsers.ThirdExplorer, name,
            "A guided walk through the city centre, across the main square and along the river before ending in the park.",
            TourDifficulty.Easy, ["walking"], new GroupSize(2, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.DefineKeyPoints(
        [
            new KeyPoint("Start", "Meeting point", "/start.png", new GeoLocation(45.24, 19.85), null, true),
            new KeyPoint("Finish", "End of the walk", "/finish.png", new GeoLocation(45.25, 19.86), null, false)
        ], new TourLength(2, false));
        tour.Publish(TourPrice.Paid(20));
        return tour;
    }
}

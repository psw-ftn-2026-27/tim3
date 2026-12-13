using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.BundlePurchasing;
using Payment.Domain.Bundles;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.BundlePurchasing;

public class BundlePurchasingQueryTests : BaseIntegrationTest
{
    private const string PurchasedBundlesUrl = "/api/payment/bundles/purchased";

    public BundlePurchasingQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers, .. BundlePurchaseSeed.All]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task An_explorer_sees_only_own_purchases_newest_first_across_pages(int page)
    {
        var buyerId = WellKnownUsers.Explorer;
        using var client = Factory.CreateClientFor(buyerId, "explorer");
        var expected = BundlePurchaseSeed.All.Where(purchase => purchase.BuyerId == buyerId)
            .OrderByDescending(purchase => purchase.PurchasedAt).ThenBy(purchase => purchase.BundleId).ToArray();
        var purchase = expected[page - 1];
        var bundle = BundleSeed.All.Single(bundle => bundle.Id == purchase.BundleId);

        var response = await client.GetFromJsonAsync<PageResult<PurchasedBundleDto>>(
            $"{PurchasedBundlesUrl}?page={page}&pageSize=1", JsonOptions);

        response!.TotalCount.Should().Be(expected.Length);
        response.Items.Should().ContainSingle().Which.Should().Be(new PurchasedBundleDto(
            bundle.Id, bundle.Name, bundle.Description, bundle.ProductIds.Count, purchase.PurchasedAt,
            purchase.PriceInEc, bundle.Status));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_purchased_bundle_shows_its_tours_and_original_payment_even_after_archiving(bool archived)
    {
        var purchase = archived ? BundlePurchaseSeed.Archived : BundlePurchaseSeed.CityAndMuseum;
        using var client = Factory.CreateClientFor(purchase.BuyerId, "explorer");
        var bundle = BundleSeed.All.Single(bundle => bundle.Id == purchase.BundleId);
        var products = bundle.ProductIds.Select(id => ProductSeed.All.Single(product => product.Id == id)).ToArray();

        var response = await client.GetFromJsonAsync<PurchasedBundleDetailsDto>(
            $"{PurchasedBundlesUrl}/{bundle.Id}", JsonOptions);

        response!.Bundle.BundleId.Should().Be(bundle.Id);
        response.Bundle.PurchasedAt.Should().Be(purchase.PurchasedAt);
        response.Bundle.PriceInEc.Should().Be(purchase.PriceInEc).And.NotBe(bundle.PriceInEc);
        response.Bundle.Status.Should().Be(archived ? BundleStatus.Archived : BundleStatus.Published);
        response.Tours.Should().Equal(products.Select(product => new PurchasedBundleTourDto(product.TourId, product.Name)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Purchases_of_other_explorers_are_as_unavailable_as_unknown_bundles(bool existsForOtherBuyer)
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var bundleId = existsForOtherBuyer ? BundlePurchaseSeed.OtherBuyer.BundleId : Guid.NewGuid();

        using var response = await client.GetAsync($"{PurchasedBundlesUrl}/{bundleId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_explorer_without_purchases_sees_an_empty_list()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");

        var response = await client.GetFromJsonAsync<PageResult<PurchasedBundleDto>>(PurchasedBundlesUrl, JsonOptions);

        response!.Items.Should().BeEmpty();
        response.TotalCount.Should().Be(BundlePurchaseSeed.All.Count(purchase => purchase.BuyerId == WellKnownUsers.SeventhExplorer));
    }

    [Theory]
    [InlineData(true, HttpStatusCode.Unauthorized)]
    [InlineData(false, HttpStatusCode.Forbidden)]
    public async Task Purchased_bundles_are_available_only_to_signed_in_explorers(bool anonymous, HttpStatusCode expected)
    {
        using var client = anonymous ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.GetAsync(PurchasedBundlesUrl);

        response.StatusCode.Should().Be(expected);
    }
}

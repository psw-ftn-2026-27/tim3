using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payment.Application.BundleCatalog;
using Payment.Application.Bundles;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.BundleCatalog;

public class BundleCatalogQueryTests : BaseIntegrationTest
{
    private const string BundlesUrl = "/api/payment/bundles";

    public BundleCatalogQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>(
            [.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers, .. BundleCatalogSeed.All, .. BundleCatalogSeed.Offers]);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task Only_available_published_offers_appear_in_the_catalog()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetFromJsonAsync<PageResult<BundleSummaryDto>>(BundlesUrl, JsonOptions);

        var available = BundleCatalogSeed.Available;
        response!.TotalCount.Should().Be(available.Length);
        response.Items.Select(bundle => bundle.Id).Should().BeEquivalentTo(available.Select(bundle => bundle.Id));
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public async Task The_catalog_filters_by_name_and_availability_before_sorting_and_paging(bool descending, int page)
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var available = BundleCatalogSeed.Available
            .Where(bundle => bundle.Name.Contains("city", StringComparison.OrdinalIgnoreCase));
        var sorted = descending ? available.OrderByDescending(bundle => bundle.PriceInEc) : available.OrderBy(bundle => bundle.PriceInEc);
        var expected = sorted.ThenBy(bundle => bundle.Id).ToList();

        var response = await client.GetFromJsonAsync<PageResult<BundleSummaryDto>>(
            $"{BundlesUrl}?name=%20cItY%20&descending={descending}&page={page}&pageSize=1", JsonOptions);

        response!.TotalCount.Should().Be(expected.Count);
        response.Items.Should().ContainSingle().Which.Id.Should().Be(expected[page - 1].Id);
    }

    [Fact]
    public async Task A_bundle_preview_shows_tours_savings_and_the_buyers_personalized_price()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var bundle = BundleSeed.PublishedCityAndMuseum;
        var cityTour = ProductSeed.CityWalk;
        var ownTour = ProductSeed.MuseumWalk;

        var response = await client.GetFromJsonAsync<BundlePreviewDto>($"{BundlesUrl}/{bundle.Id}", JsonOptions);

        response!.Bundle.Id.Should().Be(bundle.Id);
        response.Tours.Select(tour => tour.ProductId).Should().Equal(bundle.ProductIds);
        response.Tours.Select(tour => tour.PriceInEc).Should().Equal(cityTour.PriceInEc, ownTour.PriceInEc);
        response.Bundle.RegularPriceInEc.Should().Be(cityTour.PriceInEc + ownTour.PriceInEc);
        response.Bundle.SavingsInEc.Should().Be(cityTour.PriceInEc + ownTour.PriceInEc - bundle.PriceInEc);
        response.Bundle.SavingsPercent.Should().Be(25);
        response.OwnedTourIds.Should().Equal(ownTour.TourId);
        response.PersonalizedPriceInEc.Should().Be(bundle.PriceInEc - ownTour.PriceInEc);
    }

    [Theory]
    [InlineData("draft")]
    [InlineData("archived")]
    [InlineData("unavailable")]
    [InlineData("withdrawn")]
    public async Task A_bundle_without_an_available_offer_cannot_be_opened(string state)
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var bundle = state switch
        {
            "draft" => BundleSeed.Draft,
            "archived" => BundleSeed.Archived,
            "unavailable" => BundleCatalogSeed.WithUnavailableTour,
            _ => BundleCatalogSeed.WithWithdrawnOffer
        };

        using var response = await client.GetAsync($"{BundlesUrl}/{bundle.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_catalog_explicitly_rejects_a_location_filter_until_tour_coordinates_are_available()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.GetAsync(
            $"{BundlesUrl}?name=city&latitude=45.24&longitude=19.85&radiusInMetres=1000");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        problem!.Title.Should().Be("Location search is currently unavailable.");
    }
}

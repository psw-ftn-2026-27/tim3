using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.BundleAuthoring;
using Payment.Application.Bundles;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Xunit;

namespace Payment.Tests.Integration.BundleAuthoring;

public class BundleAuthoringQueryTests : BaseIntegrationTest
{
    private const string BundlesUrl = "/api/payment/bundles/manage";

    public BundleAuthoringQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers]);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task An_author_sees_only_their_bundles_with_the_savings_for_each()
    {
        var draft = BundleSeed.Draft;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");
        var regularPrice = ProductSeed.CityWalk.PriceInEc + ProductSeed.MuseumWalk.PriceInEc;

        var response = await client.GetFromJsonAsync<PageResult<BundleSummaryDto>>(BundlesUrl, JsonOptions);

        response!.TotalCount.Should().Be(BundleSeed.All.Count(bundle => bundle.AuthorId == draft.AuthorId));
        response.Items.Select(row => row.Id).Should().BeEquivalentTo(
            BundleSeed.All.Where(bundle => bundle.AuthorId == draft.AuthorId).Select(bundle => bundle.Id));
        var summary = response.Items.Single(row => row.Id == draft.Id);
        summary.TourCount.Should().Be(draft.ProductIds.Count);
        summary.RegularPriceInEc.Should().Be(regularPrice);
        summary.SavingsInEc.Should().Be(regularPrice - draft.PriceInEc);
        summary.SavingsPercent.Should().Be(25);
    }

    [Fact]
    public async Task A_draft_can_be_read_with_its_selected_tours_and_current_savings()
    {
        var draft = BundleSeed.Draft;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");

        var response = await client.GetFromJsonAsync<BundleDetailsDto>($"{BundlesUrl}/{draft.Id}", JsonOptions);

        response!.Bundle.Id.Should().Be(draft.Id);
        response.Tours.Select(tour => tour.ProductId).Should().Equal(draft.ProductIds);
        response.Tours.Select(tour => tour.PriceInEc).Should().Equal(ProductSeed.CityWalk.PriceInEc, ProductSeed.MuseumWalk.PriceInEc);
        response.Bundle.SavingsPercent.Should().Be(25);
    }

    [Fact]
    public async Task Another_authors_bundle_details_are_unavailable()
    {
        using var client = Factory.CreateClientFor(BundleSeed.OtherAuthorsDraft.AuthorId, "explorer");

        var response = await client.GetAsync($"{BundlesUrl}/{BundleSeed.Draft.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_tour_picker_finds_only_the_authors_tours_and_reports_their_availability()
    {
        var author = BundleSeed.Draft.AuthorId;
        using var client = Factory.CreateClientFor(author, "explorer");

        var response = await client.GetFromJsonAsync<List<EligibleBundleTourDto>>(
            $"{BundlesUrl}/eligible-tours?name=wAlK", JsonOptions);

        response!.Select(tour => tour.ProductId).Should().BeEquivalentTo(
            ProductSeed.All.Where(tour => tour.AuthorId == author && tour.Name.Contains("walk", StringComparison.OrdinalIgnoreCase))
                .Select(tour => tour.Id));
        response!.Single(tour => tour.ProductId == ProductSeed.ArchivedWalk.Id).IsAvailable.Should().BeFalse();
        response!.Single(tour => tour.ProductId == ProductSeed.FreeWalk.Id).IsAvailable.Should().BeTrue();
    }
}

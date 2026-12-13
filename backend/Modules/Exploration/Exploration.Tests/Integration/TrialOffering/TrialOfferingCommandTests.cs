using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TrialOffering;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Domain.Products;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TrialOffering;

public class TrialOfferingCommandTests : BaseIntegrationTest
{
    public TrialOfferingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_offers_a_trial_on_their_published_paid_tour()
    {
        var tour = TourSeed.PublishedPaidFortressGalleries;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/trial", new OfferTrialDto(2));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var paymentContext = Factory.CreateContext<DbContext>();
        var product = paymentContext.Set<Product>().Single(product => product.TourId == tour.Id);
        product.TrialOffer.Should().Be(new TrialOffer(2));
    }

    [Fact]
    public async Task Author_withdraws_the_trial_of_their_tour()
    {
        var tour = TourSeed.PublishedPaidLiman;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var response = await client.DeleteAsync($"/api/exploration/tours/{tour.Id}/trial");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var paymentContext = Factory.CreateContext<DbContext>();
        var product = paymentContext.Set<Product>().Single(product => product.TourId == tour.Id);
        product.TrialOffer.Should().BeNull();
    }

    [Fact]
    public async Task Explorer_cannot_offer_a_trial_on_another_authors_tour()
    {
        var tour = TourSeed.PublishedPaidFortressGalleries;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/trial", new OfferTrialDto(2));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var paymentContext = Factory.CreateContext<DbContext>();
        var product = paymentContext.Set<Product>().Single(product => product.TourId == tour.Id);
        product.TrialOffer.Should().BeNull();
    }

    [Fact]
    public async Task Author_cannot_offer_a_trial_on_a_free_tour()
    {
        var tour = TourSeed.PublishedFreeStrand;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/trial", new OfferTrialDto(1));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var paymentContext = Factory.CreateContext<DbContext>();
        var product = paymentContext.Set<Product>().Single(product => product.TourId == tour.Id);
        product.TrialOffer.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_offer_a_trial()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{TourSeed.PublishedPaidFortressGalleries.Id}/trial", new OfferTrialDto(2));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_offer_a_trial()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{TourSeed.PublishedPaidFortressGalleries.Id}/trial", new OfferTrialDto(2));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_withdraw_a_trial()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/exploration/tours/{TourSeed.PublishedPaidLiman.Id}/trial");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_withdraw_a_trial()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/exploration/tours/{TourSeed.PublishedPaidLiman.Id}/trial");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}

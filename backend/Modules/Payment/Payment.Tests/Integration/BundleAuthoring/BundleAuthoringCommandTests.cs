using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.BundleAuthoring;
using Payment.Domain.Bundles;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.BundleAuthoring;

public class BundleAuthoringCommandTests : BaseIntegrationTest
{
    private const string BundlesUrl = "/api/payment/bundles/manage";

    public BundleAuthoringCommandTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers]);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task An_author_can_save_a_draft_with_their_own_tours()
    {
        var authorId = BundleSeed.Draft.AuthorId;
        using var client = Factory.CreateClientFor(authorId, "explorer");
        var request = DraftInput();

        var response = await client.PostAsJsonAsync(BundlesUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var draft = await context.Bundles.SingleAsync(bundle => bundle.Id == id);
        draft.AuthorId.Should().Be(authorId);
        draft.Status.Should().Be(BundleStatus.Draft);
        draft.ProductIds.Should().Equal(request.ProductIds);
        (await context.Products.AnyAsync(product => product.BundleId == id)).Should().BeFalse();
    }

    [Fact]
    public async Task An_author_can_change_the_contents_and_price_of_their_draft()
    {
        var draft = BundleSeed.Draft;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");
        var request = new SaveBundleDto("New name", "New description", 10, [ProductSeed.MuseumWalk.Id]);

        var response = await client.PutAsJsonAsync(BundleUrl(draft.Id), request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var saved = await context.Bundles.SingleAsync(bundle => bundle.Id == draft.Id);
        saved.ProductIds.Should().Equal(request.ProductIds);
        saved.PriceInEc.Should().Be(request.PriceInEc);
        saved.Name.Should().Be(request.Name);
        saved.Description.Should().Be(request.Description);
    }

    [Fact]
    public async Task An_author_can_delete_their_draft()
    {
        var draft = BundleSeed.Draft;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");

        var response = await client.DeleteAsync(BundleUrl(draft.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.AnyAsync(bundle => bundle.Id == draft.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Publishing_a_bundle_stores_a_matching_product()
    {
        var draft = BundleSeed.Draft;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");

        var response = await client.PostAsync(BundleUrl(draft.Id, "/publish"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var saved = await context.Bundles.SingleAsync(bundle => bundle.Id == draft.Id);
        var offer = await context.Products.SingleAsync(product => product.BundleId == draft.Id);
        saved.Status.Should().Be(BundleStatus.Published);
        offer.Should().BeEquivalentTo(new { draft.Name, draft.AuthorId, draft.PriceInEc, IsWithdrawn = false });
    }

    [Fact]
    public async Task Publishing_cannot_succeed_while_a_member_tour_is_unavailable()
    {
        var draft = BundleSeed.DraftWithUnavailableTour;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");

        var response = await client.PostAsync(BundleUrl(draft.Id, "/publish"), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.SingleAsync(bundle => bundle.Id == draft.Id)).Status.Should().Be(BundleStatus.Draft);
        (await context.Products.AnyAsync(product => product.BundleId == draft.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task A_conflicting_sale_product_leaves_the_bundle_in_draft()
    {
        var draft = BundleSeed.DraftWithConflictingOffer;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");

        var response = await client.PostAsync(BundleUrl(draft.Id, "/publish"), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.SingleAsync(bundle => bundle.Id == draft.Id)).Status.Should().Be(BundleStatus.Draft);
        var offer = await context.Products.SingleAsync(product => product.BundleId == draft.Id);
        offer.Should().BeEquivalentTo(BundleSeed.Conflict);
    }

    [Fact]
    public async Task Archiving_a_bundle_withdraws_its_sale_product_and_keeps_purchases()
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers, .. BundlePurchaseSeed.All]);
        var published = BundleSeed.PublishedCityAndMuseum;
        using var client = Factory.CreateClientFor(published.AuthorId, "explorer");

        var response = await client.PostAsync(BundleUrl(published.Id, "/archive"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.SingleAsync(bundle => bundle.Id == published.Id)).Status.Should().Be(BundleStatus.Archived);
        var offer = await context.Products.SingleAsync(product => product.Id == BundleSeed.CityAndMuseumOffer.Id);
        offer.IsWithdrawn.Should().BeTrue();
        (await context.BundlePurchases.ToListAsync()).Should().BeEquivalentTo(BundlePurchaseSeed.All);
        (await context.TourPurchaseTokens.ToListAsync()).Should().BeEquivalentTo(TourPurchaseTokenSeed.All);
    }

    [Theory]
    [InlineData("PUT", "")]
    [InlineData("DELETE", "")]
    [InlineData("POST", "/publish")]
    [InlineData("POST", "/archive")]
    public async Task An_author_cannot_change_another_authors_bundle(string method, string action)
    {
        var bundle = action == "/archive" ? BundleSeed.PublishedCityAndMuseum : BundleSeed.Draft;
        using var client = Factory.CreateClientFor(BundleSeed.OtherAuthorsDraft.AuthorId, "explorer");
        using var request = new HttpRequestMessage(new HttpMethod(method), BundleUrl(bundle.Id, action))
        {
            Content = method == "PUT" ? JsonContent.Create(DraftInput()) : null
        };

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Bundles.SingleAsync(row => row.Id == bundle.Id)).Should().BeEquivalentTo(bundle);
    }

    [Theory]
    [InlineData("POST", "create", null, HttpStatusCode.Unauthorized)]
    [InlineData("PUT", "", null, HttpStatusCode.Unauthorized)]
    [InlineData("DELETE", "", null, HttpStatusCode.Unauthorized)]
    [InlineData("POST", "/publish", null, HttpStatusCode.Unauthorized)]
    [InlineData("POST", "/archive", null, HttpStatusCode.Unauthorized)]
    [InlineData("POST", "create", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("PUT", "", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("DELETE", "", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("POST", "/publish", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("POST", "/archive", "administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_manage_bundles(
        string method, string action, string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, role);
        var url = action == "create" ? BundlesUrl : BundleUrl(BundleSeed.Draft.Id, action);
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = action == "create" || method == "PUT" ? JsonContent.Create(DraftInput()) : null
        };

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(expected);
    }

    private static SaveBundleDto DraftInput()
    {
        return new SaveBundleDto("New bundle", "A new description", 20, [ProductSeed.CityWalk.Id, ProductSeed.MuseumWalk.Id]);
    }

    private static string BundleUrl(Guid id, string action = "") => $"{BundlesUrl}/{id}{action}";
}

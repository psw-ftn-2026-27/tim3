using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCollectionAuthoring;
using Payment.Domain.PartnerCampaigns;
using Payment.Domain.PartnerCollections;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PartnerCollectionAuthoring;

public class PartnerCollectionAuthoringCommandTests : BaseIntegrationTest
{
    private const string CollectionsUrl = "/api/payment/partner-collections";

    public PartnerCollectionAuthoringCommandTests(PaymentApiFactory factory) : base(factory)
    {
        Seed(PartnerCampaignSeed.CollectionOffers);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task A_partner_can_save_an_empty_draft()
    {
        var owner = WellKnownUsers.Explorer;
        using var client = Factory.CreateClientFor(owner, "explorer");
        var details = new SavePartnerCollectionDto("Sunday walks", "A new series of recommendations.");

        var response = await client.PostAsJsonAsync(CollectionsUrl, details);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var collectionId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var saved = Factory.CreateContext<PaymentDbContext>();
        var collection = await saved.PartnerCollections.SingleAsync(collection => collection.Id == collectionId);
        collection.PartnerId.Should().Be(owner);
        collection.Name.Should().Be(details.Name);
        collection.Description.Should().Be(details.Description);
        collection.Status.Should().Be(PartnerCollectionStatus.Draft);
        collection.PublicCode.Should().BeNull();
        collection.ProductIds.Should().BeEmpty();
    }

    [Fact]
    public async Task A_partner_can_add_a_tour_from_an_active_offer()
    {
        var draft = PartnerCollectionSeed.EmptyDraft;
        using var client = Factory.CreateClientFor(draft.PartnerId, "explorer");
        var offer = new AddPartnerRecommendationDto(ProductSeed.CityWalk.Id, PartnerCampaignSeed.ActiveCity.Id);

        var response = await client.PostAsJsonAsync($"{Url(draft.Id)}/recommendations", offer);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadProductsAsync(draft.Id)).Should().Equal(ProductSeed.CityWalk.Id);
    }

    [Fact]
    public async Task A_partner_cannot_add_their_own_tour()
    {
        var draft = PartnerCollectionSeed.DraftByTourAuthor;
        using var client = Factory.CreateClientFor(draft.PartnerId, "explorer");
        var offer = new AddPartnerRecommendationDto(ProductSeed.CityWalk.Id, PartnerCampaignSeed.ActiveCity.Id);

        var response = await client.PostAsJsonAsync($"{Url(draft.Id)}/recommendations", offer);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadProductsAsync(draft.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_new_campaign_does_not_replace_the_expired_offer_the_partner_selected()
    {
        Seed(PartnerCampaignSeed.ReplacementOffers);
        var draft = PartnerCollectionSeed.DraftWithRiverRecommendation;
        using var client = Factory.CreateClientFor(draft.PartnerId, "explorer");
        var staleOffer = new AddPartnerRecommendationDto(ProductSeed.CityWalk.Id, PartnerCampaignSeed.ReplacedCity.Id);

        var response = await client.PostAsJsonAsync($"{Url(draft.Id)}/recommendations", staleOffer);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadProductsAsync(draft.Id)).Should().Equal(draft.ProductIds);
    }

    [Fact]
    public async Task A_partner_can_remove_one_of_the_published_recommendations()
    {
        var collection = PartnerCollectionSeed.Published;
        using var client = Factory.CreateClientFor(collection.PartnerId, "explorer");

        var response = await client.DeleteAsync($"{Url(collection.Id)}/recommendations/{ProductSeed.CityWalk.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadProductsAsync(collection.Id)).Should().Equal(ProductSeed.OtherAuthorRiverWalk.Id);
    }

    [Fact]
    public async Task A_partner_can_move_a_recommendation_in_the_saved_order()
    {
        var collection = PartnerCollectionSeed.Published;
        using var client = Factory.CreateClientFor(collection.PartnerId, "explorer");
        var move = new MovePartnerRecommendationDto(PartnerRecommendationDirection.Up);

        var response = await client.PostAsJsonAsync(
            $"{Url(collection.Id)}/recommendations/{ProductSeed.OtherAuthorRiverWalk.Id}/move", move, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadProductsAsync(collection.Id)).Should().Equal(ProductSeed.OtherAuthorRiverWalk.Id, ProductSeed.CityWalk.Id);
    }

    [Fact]
    public async Task Publishing_a_draft_creates_its_public_code()
    {
        var draft = PartnerCollectionSeed.DraftWithRecommendations;
        using var client = Factory.CreateClientFor(draft.PartnerId, "explorer");

        var response = await client.PostAsync($"{Url(draft.Id)}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var saved = Factory.CreateContext<PaymentDbContext>();
        var collection = await saved.PartnerCollections.SingleAsync(collection => collection.Id == draft.Id);
        collection.Status.Should().Be(PartnerCollectionStatus.Published);
        collection.PublicCode.Should().NotBeNull();
        collection.ProductIds.Should().Equal(draft.ProductIds);
    }

    [Fact]
    public async Task Updating_published_details_keeps_the_same_public_code()
    {
        var collection = PartnerCollectionSeed.Published;
        using var client = Factory.CreateClientFor(collection.PartnerId, "explorer");
        var details = new SavePartnerCollectionDto("Walks at dusk", "Explore the city as the sun sets.");

        var response = await client.PutAsJsonAsync(Url(collection.Id), details);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var saved = Factory.CreateContext<PaymentDbContext>();
        var actual = await saved.PartnerCollections.SingleAsync(row => row.Id == collection.Id);
        actual.Name.Should().Be(details.Name);
        actual.Description.Should().Be(details.Description);
        actual.PublicCode.Should().Be(collection.PublicCode);
        actual.Status.Should().Be(PartnerCollectionStatus.Published);
    }

    [Fact]
    public async Task Withdrawing_a_collection_closes_the_publication_but_keeps_the_collection()
    {
        var collection = PartnerCollectionSeed.Published;
        using var client = Factory.CreateClientFor(collection.PartnerId, "explorer");

        var response = await client.PostAsync($"{Url(collection.Id)}/withdraw", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var saved = Factory.CreateContext<PaymentDbContext>();
        var actual = await saved.PartnerCollections.SingleAsync(row => row.Id == collection.Id);
        actual.Status.Should().Be(PartnerCollectionStatus.Withdrawn);
        actual.PublicCode.Should().Be(collection.PublicCode);
        actual.ProductIds.Should().Equal(collection.ProductIds);
    }

    [Theory]
    [InlineData("update")]
    [InlineData("add")]
    [InlineData("remove")]
    [InlineData("move")]
    [InlineData("publish")]
    [InlineData("withdraw")]
    public async Task A_partner_cannot_change_a_collection_owned_by_someone_else(string command)
    {
        var draft = PartnerCollectionSeed.DraftWithRecommendations;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var request = Request(command, draft.Id);

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var saved = Factory.CreateContext<PaymentDbContext>();
        var actual = await saved.PartnerCollections.SingleAsync(row => row.Id == draft.Id);
        actual.Name.Should().Be(draft.Name);
        actual.Status.Should().Be(draft.Status);
        actual.ProductIds.Should().Equal(draft.ProductIds);
    }

    [Theory]
    [InlineData("create", null, HttpStatusCode.Unauthorized)]
    [InlineData("update", null, HttpStatusCode.Unauthorized)]
    [InlineData("add", null, HttpStatusCode.Unauthorized)]
    [InlineData("remove", null, HttpStatusCode.Unauthorized)]
    [InlineData("move", null, HttpStatusCode.Unauthorized)]
    [InlineData("publish", null, HttpStatusCode.Unauthorized)]
    [InlineData("withdraw", null, HttpStatusCode.Unauthorized)]
    [InlineData("create", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("update", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("add", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("remove", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("move", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("publish", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("withdraw", "administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_manage_collections(
        string command, string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, role);
        using var request = Request(command, PartnerCollectionSeed.DraftWithRecommendations.Id);

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(expected);
    }

    private void Seed(IEnumerable<PartnerCampaign> campaigns)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. campaigns, .. PartnerCollectionSeed.All]);
    }

    private async Task<IReadOnlyList<Guid>> ReadProductsAsync(Guid collectionId)
    {
        using var saved = Factory.CreateContext<PaymentDbContext>();
        var collection = await saved.PartnerCollections.SingleAsync(collection => collection.Id == collectionId);
        return collection.ProductIds;
    }

    private static string Url(Guid collectionId) => $"{CollectionsUrl}/{collectionId}";

    private static HttpRequestMessage Request(string command, Guid collectionId)
    {
        var url = Url(collectionId);
        var recommendation = $"{url}/recommendations/{ProductSeed.CityWalk.Id}";

        return command switch
        {
            "create" => new HttpRequestMessage(HttpMethod.Post, CollectionsUrl) { Content = CollectionDetails() },
            "update" => new HttpRequestMessage(HttpMethod.Put, url) { Content = CollectionDetails() },
            "add" => new HttpRequestMessage(HttpMethod.Post, $"{url}/recommendations")
            {
                Content = JsonContent.Create(new AddPartnerRecommendationDto(
                    ProductSeed.CityWalk.Id, PartnerCampaignSeed.ActiveCity.Id))
            },
            "remove" => new HttpRequestMessage(HttpMethod.Delete, recommendation),
            "move" => new HttpRequestMessage(HttpMethod.Post, $"{recommendation}/move")
            {
                Content = JsonContent.Create(new MovePartnerRecommendationDto(PartnerRecommendationDirection.Down), options: JsonOptions)
            },
            "publish" => new HttpRequestMessage(HttpMethod.Post, $"{url}/publish"),
            "withdraw" => new HttpRequestMessage(HttpMethod.Post, $"{url}/withdraw"),
            _ => throw new ArgumentException("Unknown collection command.", nameof(command))
        };
    }

    private static JsonContent CollectionDetails() => JsonContent.Create(new SavePartnerCollectionDto("Notes", "A new description."));
}

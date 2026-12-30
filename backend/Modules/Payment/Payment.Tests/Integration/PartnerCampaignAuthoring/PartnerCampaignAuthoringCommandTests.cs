using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Payment.Application.PartnerCampaignAuthoring;
using Payment.Domain.PartnerCampaigns;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PartnerCampaignAuthoring;

public class PartnerCampaignAuthoringCommandTests : BaseIntegrationTest
{
    private const string CampaignsUrl = "/api/payment/partner-campaigns";

    public PartnerCampaignAuthoringCommandTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. PartnerCampaignSeed.All]);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task A_new_campaign_is_listed_first_and_an_author_can_end_it_without_changing_its_planned_period()
    {
        var product = ProductSeed.MuseumWalk;
        using var client = Factory.CreateClientFor(product.AuthorId, "explorer");
        var request = InputFor(product.Id);
        var expectedPeriod = new CampaignPeriod(request.StartsOn, request.EndsOn);
        (PartnerCampaignSeed.ScheduledMuseum.Period.StartsOn > request.StartsOn)
            .Should().BeTrue("the older campaign has a later planned start");

        var response = await client.PostAsJsonAsync(CampaignsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var campaignId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        var page = await client.GetFromJsonAsync<PageResult<PartnerCampaignDto>>($"{CampaignsUrl}?pageSize=1", JsonOptions);
        var listed = page!.Items.Should().ContainSingle().Which;
        listed.Id.Should().Be(campaignId);
        listed.Name.Should().Be(request.Name);
        listed.Status.Should().Be(PartnerCampaignStatus.Active);
        listed.StartsOn.Should().Be(expectedPeriod.StartsOn);
        listed.EndsOn.Should().Be(expectedPeriod.EndsOn);
        listed.Products.Select(tour => tour.Id).Should().Equal(product.Id);
        listed.CommissionPercent.Should().Be(request.CommissionPercent);

        var endResponse = await client.PostAsync(EndUrl(campaignId), null);

        endResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var updatedPage = await client.GetFromJsonAsync<PageResult<PartnerCampaignDto>>($"{CampaignsUrl}?pageSize=1", JsonOptions);
        var ended = updatedPage!.Items.Should().ContainSingle().Which;
        ended.Id.Should().Be(campaignId);
        ended.Status.Should().Be(PartnerCampaignStatus.Ended);
        ended.StartsOn.Should().Be(expectedPeriod.StartsOn);
        ended.EndsOn.Should().Be(expectedPeriod.EndsOn);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var saved = await context.PartnerCampaigns.SingleAsync(campaign => campaign.Id == campaignId);
        saved.AuthorId.Should().Be(product.AuthorId);
        saved.Period.Should().Be(expectedPeriod);
        saved.EndedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task A_tour_that_ceases_to_be_available_after_selection_is_rejected()
    {
        var product = ProductSeed.MuseumWalk;
        using var client = Factory.CreateClientFor(product.AuthorId, "explorer");
        var offered = await client.GetFromJsonAsync<List<PartnerCampaignProductDto>>($"{CampaignsUrl}/available-products", JsonOptions);
        offered.Should().Contain(tour => tour.Id == product.Id);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All.Where(tour => tour.Id != product.TourId));
        var request = InputFor(product.Id);

        var response = await client.PostAsJsonAsync(CampaignsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.PartnerCampaigns.CountAsync()).Should().Be(PartnerCampaignSeed.All.Length);
    }

    [Fact]
    public async Task Two_concurrent_overlapping_campaigns_for_the_same_tour_leave_only_one_new_campaign()
    {
        var product = ProductSeed.MuseumWalk;
        using var firstAuthor = Factory.CreateClientFor(product.AuthorId, "explorer");
        using var secondAuthor = Factory.CreateClientFor(product.AuthorId, "explorer");
        var first = InputFor(product.Id);
        var second = first with { Name = "Competing campaign" };
        var originalCount = PartnerCampaignSeed.All.Length;
        using var database = Factory.CreateContext<PaymentDbContext>();
        await using var connection = new NpgsqlConnection(database.Database.GetDbConnection().ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var holdProductWrites = new NpgsqlCommand(
            """LOCK TABLE payment."Products" IN SHARE MODE""", connection, transaction);
        await holdProductWrites.ExecuteNonQueryAsync();

        var pending = Task.WhenAll(
            firstAuthor.PostAsJsonAsync(CampaignsUrl, first), secondAuthor.PostAsJsonAsync(CampaignsUrl, second));
        var bothBlocked = await BothCampaignsReachedTheWriteAsync(connection, transaction);
        await transaction.RollbackAsync();
        var responses = await pending;

        bothBlocked.Should().BeTrue("both requests must try to write against the same product revision");
        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.Created, HttpStatusCode.BadRequest]);
        using var saved = Factory.CreateContext<PaymentDbContext>();
        (await saved.PartnerCampaigns.CountAsync()).Should().Be(originalCount + 1);
        var newCampaigns = await saved.PartnerCampaigns
            .Where(campaign => campaign.Name == first.Name || campaign.Name == second.Name)
            .ToListAsync();
        newCampaigns.Should().ContainSingle().Which.ProductIds.Should().Equal(product.Id);
    }

    [Fact]
    public async Task An_author_cannot_end_another_authors_campaign()
    {
        var campaign = PartnerCampaignSeed.ActiveCity;
        using var client = Factory.CreateClientFor(PartnerCampaignSeed.OtherAuthorsCampaign.AuthorId, "explorer");

        var response = await client.PostAsync(EndUrl(campaign.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var saved = await context.PartnerCampaigns.SingleAsync(row => row.Id == campaign.Id);
        saved.EndedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(true, null, HttpStatusCode.Unauthorized)]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, "administrator", HttpStatusCode.Forbidden)]
    [InlineData(false, "administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_manage_campaigns(
        bool create, string? role, HttpStatusCode expected)
    {
        using var client = role is null
            ? Factory.CreateClient()
            : Factory.CreateClientFor(WellKnownUsers.Administrator, role);
        using var request = new HttpRequestMessage(HttpMethod.Post, create ? CampaignsUrl : EndUrl(PartnerCampaignSeed.ActiveCity.Id))
        {
            Content = create ? JsonContent.Create(InputFor(ProductSeed.MuseumWalk.Id)) : null
        };

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(expected);
    }

    private static CreatePartnerCampaignDto InputFor(Guid productId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new CreatePartnerCampaignDto("Winter partner campaign", today, today.AddDays(1), 20, [productId]);
    }

    private static string EndUrl(Guid campaignId) => $"{CampaignsUrl}/{campaignId}/end";

    private static async Task<bool> BothCampaignsReachedTheWriteAsync(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        await using var waitingWriters = new NpgsqlCommand(
            """
            SELECT count(*)
            FROM pg_locks
            WHERE relation = 'payment."Products"'::regclass
              AND database = (SELECT oid FROM pg_database WHERE datname = current_database())
              AND mode = 'RowExclusiveLock'
              AND NOT granted
            """, connection, transaction);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            if (await waitingWriters.ExecuteScalarAsync() is 2L)
            {
                return true;
            }

            await Task.Delay(25);
        }

        return false;
    }
}

using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.TourTrial;

public class TourTrialCommandTests : BaseIntegrationTest
{
    public TourTrialCommandTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    private static string TrialUrl(Guid tourId) => $"/api/payment/trials/{tourId}";

    [Fact]
    public async Task Buyer_starts_a_trial_with_the_free_parts_of_the_offer_and_a_seven_day_deadline()
    {
        var product = ProductSeed.OtherAuthorRiverWalk;
        var buyerId = WellKnownUsers.SeventhExplorer;
        using var client = Factory.CreateClientFor(buyerId, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var trialCountBefore = await arrangeContext.Trials.CountAsync();

        var response = await client.PostAsync(TrialUrl(product.TourId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        (await assertContext.Trials.CountAsync()).Should().Be(trialCountBefore + 1);
        var trial = await assertContext.Trials.SingleAsync(row => row.BuyerId == buyerId && row.TourId == product.TourId);
        trial.FreeParts.Should().Be(product.TrialOffer!.FreeParts);
        trial.StartedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        trial.ExpiresAt.Should().Be(trial.StartedAt.AddDays(7));
    }

    [Fact]
    public async Task Buyer_who_already_tried_the_tour_cannot_start_another_trial()
    {
        var existing = TrialSeed.ExplorerExpiredTrialOfRiverWalk;
        using var client = Factory.CreateClientFor(existing.BuyerId, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var trialCountBefore = await arrangeContext.Trials.CountAsync();

        var response = await client.PostAsync(TrialUrl(existing.TourId), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        (await assertContext.Trials.CountAsync()).Should().Be(trialCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_trial()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsync(TrialUrl(ProductSeed.OtherAuthorRiverWalk.TourId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_trial()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(TrialUrl(ProductSeed.OtherAuthorRiverWalk.TourId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}

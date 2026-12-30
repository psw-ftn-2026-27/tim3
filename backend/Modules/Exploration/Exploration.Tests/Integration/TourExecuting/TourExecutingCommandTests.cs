using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourExecuting;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class TourExecutingCommandTests : BaseIntegrationTest
{
    private const string StartUrl = "/api/exploration/tour-executions";
    private const string AbandonUrl = "/api/exploration/tour-executions/active/abandon";
    private const string CheckUrl = "/api/exploration/tour-executions/active/check";

    public TourExecutingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_starts_a_purchased_tour_from_their_set_position()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");
        var tourId = TourPurchaseTokenSeed.PublishedVineyardsForFifthExplorer.TourId;
        var position = UserPositionSeed.FifthExplorerAtTheFamilyCellar.Coordinates;
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl, new StartTourDto(tourId));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var executionId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore + 1);
        var stored = assertContext.TourExecutions.Single(row => row.Id == executionId);
        stored.Status.Should().Be(TourExecutionStatus.Active);
        stored.TouristId.Should().Be(WellKnownUsers.FifthExplorer);
        stored.TourId.Should().Be(tourId);
        stored.StartPosition.Should().Be(new GeoLocation(position.Latitude, position.Longitude));
        stored.StartedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.EndedAt.Should().BeNull();
    }

    [Fact]
    public async Task Tourist_with_an_active_tour_cannot_start_another()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl,
            new StartTourDto(TourPurchaseTokenSeed.PublishedOldTownForThirdExplorer.TourId));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Tourist_cannot_start_a_tour_they_have_not_purchased()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl, new StartTourDto(TourSeed.PublishedPaidFortressGalleries.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Tourist_cannot_start_a_purchased_tour_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl,
            new StartTourDto(TourPurchaseTokenSeed.MissingTourForSecondExplorer.TourId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Tourist_cannot_start_a_tour_without_a_set_position()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl,
            new StartTourDto(TourPurchaseTokenSeed.ArchivedFreeTourForSecondExplorer.TourId));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Tourist_on_a_trial_starts_the_tour()
    {
        var trial = TrialSeed.SixthExplorerActiveTrialOfLiman;
        var client = Factory.CreateClientFor(trial.BuyerId, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl, new StartTourDto(trial.TourId));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var executionId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore + 1);
        var stored = assertContext.TourExecutions.Single(row => row.Id == executionId);
        stored.TouristId.Should().Be(trial.BuyerId);
        stored.TourId.Should().Be(trial.TourId);
        stored.Status.Should().Be(TourExecutionStatus.Active);
    }

    [Fact]
    public async Task Epic_subscriber_starts_a_paid_tour_they_did_not_buy()
    {
        var client = Factory.CreateClientFor(SubscriptionSeed.EpicSubscriberId, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl, new StartTourDto(TourSeed.PublishedPaidLiman.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var executionId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore + 1);
        var stored = assertContext.TourExecutions.Single(row => row.Id == executionId);
        stored.TouristId.Should().Be(SubscriptionSeed.EpicSubscriberId);
        stored.TourId.Should().Be(TourSeed.PublishedPaidLiman.Id);
    }

    [Fact]
    public async Task Tourist_whose_trial_expired_cannot_start_the_tour()
    {
        var trial = TrialSeed.FifthExplorerExpiredTrialOfLiman;
        var client = Factory.CreateClientFor(trial.BuyerId, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var executionCountBefore = arrangeContext.TourExecutions.Count();

        var response = await client.PostAsJsonAsync(StartUrl, new StartTourDto(trial.TourId));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count().Should().Be(executionCountBefore);
    }

    [Fact]
    public async Task Tourist_whose_trial_expired_abandons_their_active_tour()
    {
        var execution = TourExecutionSeed.FourthExplorerActiveOnLimanAfterTheTrialExpired;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var response = await client.PostAsync(AbandonUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(row => row.Id == execution.Id);
        stored.Status.Should().Be(TourExecutionStatus.Abandoned);
        stored.EndedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Tourist_abandons_their_active_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var execution = TourExecutionSeed.ThirdExplorerActiveOnTheOldTown;

        var response = await client.PostAsync(AbandonUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(row => row.Id == execution.Id);
        stored.Status.Should().Be(TourExecutionStatus.Abandoned);
        stored.EndedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Tourist_without_an_active_tour_cannot_abandon()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var abandonedCountBefore = arrangeContext.TourExecutions.Count(row => row.Status == TourExecutionStatus.Abandoned);

        var response = await client.PostAsync(AbandonUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Count(row => row.Status == TourExecutionStatus.Abandoned).Should().Be(abandonedCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(StartUrl, new StartTourDto(TourSeed.PublishedVineyards.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(StartUrl, new StartTourDto(TourSeed.PublishedVineyards.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_abandon_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(AbandonUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_abandon_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(AbandonUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_near_the_next_key_point_reaches_it_and_their_activity_is_recorded()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var execution = TourExecutionSeed.ThirdExplorerActiveOnTheOldTown;
        var firstKeyPoint = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.KeyPoints.Single(keyPoint => keyPoint.Order == 1);

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(row => row.Id == execution.Id);
        stored.Completions.Should().ContainSingle();
        stored.Completions[0].KeyPointId.Should().Be(firstKeyPoint.Id);
        stored.Completions[0].ReachedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.LastActivity.Should().BeAfter(execution.LastActivity);
        stored.Status.Should().Be(TourExecutionStatus.Active);
    }

    [Fact]
    public async Task Tourist_far_from_the_next_key_point_reaches_nothing_but_their_activity_is_recorded()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");
        var execution = TourExecutionSeed.EighthExplorerActiveOnTheOldTownPastTheMainSquare;

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(row => row.Id == execution.Id);
        stored.Completions.Select(completion => completion.KeyPointId)
            .Should().Equal(execution.Completions.Select(completion => completion.KeyPointId));
        stored.LastActivity.Should().BeAfter(execution.LastActivity);
    }

    [Fact]
    public async Task Tourist_on_a_trial_with_two_free_key_points_standing_on_the_third_does_not_reach_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        var execution = TourExecutionSeed.NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman;
        var third = TourSeed.PublishedPaidLiman.KeyPoints.Single(keyPoint => keyPoint.Order == 3);

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(row => row.Id == execution.Id);
        stored.Completions.Should().NotContain(completion => completion.KeyPointId == third.Id);
        stored.Completions.Select(completion => completion.KeyPointId)
            .Should().Equal(execution.Completions.Select(completion => completion.KeyPointId));
        stored.Status.Should().Be(TourExecutionStatus.Active);
    }

    [Fact]
    public async Task Tourist_who_bought_the_tour_during_the_trial_reaches_the_next_key_point_on_the_same_execution()
    {
        var execution = TourExecutionSeed.LimanPastTheFreeKeyPointsBoughtDuringTheTrial;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");
        var third = TourSeed.PublishedPaidLiman.KeyPoints.Single(keyPoint => keyPoint.Order == 3);

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourExecutions.Single(row => row.Id == execution.Id);
        stored.Completions.Select(completion => completion.KeyPointId)
            .Should().Equal([.. execution.Completions.Select(completion => completion.KeyPointId), third.Id]);
    }

    [Fact]
    public async Task Tourist_without_an_active_tour_cannot_check_their_progress()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var completed = TourExecutionSeed.SixthExplorerCompletedTheOldTown;
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var lastActivityBefore = arrangeContext.TourExecutions.Single(row => row.Id == completed.Id).LastActivity;

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Single(row => row.Id == completed.Id).LastActivity.Should().Be(lastActivityBefore);
    }

    [Fact]
    public async Task Tourist_without_a_set_position_cannot_check_their_progress()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");
        var execution = TourExecutionSeed.SeventhExplorerActiveOnTheVineyards;
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var lastActivityBefore = arrangeContext.TourExecutions.Single(row => row.Id == execution.Id).LastActivity;

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourExecutions.Single(row => row.Id == execution.Id).LastActivity.Should().Be(lastActivityBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_check_progress()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_progress()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}

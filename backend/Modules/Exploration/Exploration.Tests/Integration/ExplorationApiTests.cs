using Exploration.Contracts;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration;

// Other modules reach Exploration only through IExplorationApi, so the contract is tested the way
// they call it: resolved from the host's container, one call per test.
public class ExplorationApiTests : BaseIntegrationTest
{
    public ExplorationApiTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Another_module_learns_who_the_author_of_a_tour_is()
    {
        var tour = TourSeed.SecondExplorersTrail;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var authorId = await explorationApi.GetTourAuthorIdAsync(tour.Id);

        authorId.Should().Be(WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Another_module_gets_no_author_for_a_tour_that_does_not_exist()
    {
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var authorId = await explorationApi.GetTourAuthorIdAsync(Guid.NewGuid());

        authorId.Should().BeNull();
    }

    [Theory]
    [InlineData(TourStatus.Published, true)]
    [InlineData(TourStatus.Draft, false)]
    [InlineData(TourStatus.Archived, false)]
    public async Task Another_module_can_offer_only_published_tours(TourStatus status, bool expectedAvailability)
    {
        var tour = TourSeed.All.First(tour => tour.Status == status);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var available = await explorationApi.GetTourAvailabilityAsync(tour.Id);

        available.Should().Be(expectedAvailability);
    }

    [Fact]
    public async Task A_missing_tour_is_unavailable_to_another_module()
    {
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();
        var tourId = Guid.NewGuid();

        var available = await explorationApi.GetTourAvailabilityAsync(tourId);

        available.Should().BeFalse();
    }

    [Fact]
    public async Task Another_module_gets_tour_names_whatever_the_status()
    {
        Tour[] tours = [TourSeed.FortressWalk, TourSeed.PublishedVineyards, TourSeed.ArchivedHomesteads];
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var names = await explorationApi.GetTourNamesAsync(tours.Select(tour => tour.Id).ToList());

        names.Should().BeEquivalentTo(tours.Select(tour => new TourName(tour.Id, tour.Name)));
    }

    [Fact]
    public async Task Another_module_gets_no_name_for_a_tour_that_does_not_exist()
    {
        var tour = TourSeed.PublishedMonasteries;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var names = await explorationApi.GetTourNamesAsync([tour.Id, Guid.NewGuid()]);

        names.Should().BeEquivalentTo(new[] { new TourName(tour.Id, tour.Name) });
    }

    [Fact]
    public async Task Another_module_finds_published_tours_by_part_of_the_name_ignoring_case()
    {
        var expected = TourSeed.All
            .Where(tour => tour.Status == TourStatus.Published)
            .Where(tour => tour.Name.Contains("manastir", StringComparison.OrdinalIgnoreCase))
            .Select(tour => new TourName(tour.Id, tour.Name));
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var result = await explorationApi.SearchPublishedToursAsync("MaNaStIr", 1, 10);

        result.Items.Should().BeEquivalentTo(expected);
    }

    [Theory]
    [InlineData(TourStatus.Draft)]
    [InlineData(TourStatus.Archived)]
    public async Task Another_module_does_not_find_a_tour_that_is_not_published(TourStatus status)
    {
        var tour = TourSeed.All.First(tour => tour.Status == status);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var result = await explorationApi.SearchPublishedToursAsync(tour.Name, 1, 10);

        result.Items.Should().NotContain(name => name.TourId == tour.Id);
    }

    [Fact]
    public async Task Another_module_pages_through_all_published_tours_by_name_with_an_empty_text()
    {
        var published = TourSeed.All
            .Where(tour => tour.Status == TourStatus.Published)
            .OrderBy(tour => tour.Name, StringComparer.Ordinal)
            .ToList();
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var result = await explorationApi.SearchPublishedToursAsync("", 2, 1);

        result.Items.Should().Equal(new TourName(published[1].Id, published[1].Name));
        result.TotalCount.Should().Be(published.Count);
    }

    [Fact]
    public async Task Another_module_learns_which_of_the_given_users_completed_a_tour()
    {
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        List<Guid> userIds =
        [
            TourExecutionSeed.SixthExplorerCompletedTheOldTown.TouristId,
            TourExecutionSeed.ThirdExplorerActiveOnTheOldTown.TouristId,
            TourExecutionSeed.EighthExplorerActiveOnTheOldTownPastTheMainSquare.TouristId,
            WellKnownUsers.Explorer
        ];
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var completers = await explorationApi.GetTourCompletersAsync(tour.Id, userIds);

        completers.Should().Equal(TourExecutionSeed.SixthExplorerCompletedTheOldTown.TouristId);
    }

    [Fact]
    public async Task Another_module_learns_that_nobody_completed_a_tour_they_did_not_complete()
    {
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var completers = await explorationApi.GetTourCompletersAsync(
            TourSeed.PublishedVineyards.Id, [TourExecutionSeed.SixthExplorerCompletedTheOldTown.TouristId]);

        completers.Should().BeEmpty();
    }

    [Fact]
    public async Task Another_module_learns_which_tours_a_user_completed()
    {
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var completed = await explorationApi.GetCompletedToursAsync(TourExecutionSeed.SixthExplorerCompletedTheOldTown.TouristId);

        completed.Should().Equal(new CompletedTour(tour.Id, tour.Name, tour.Difficulty.ToString()));
    }

    // The run reached three key points of one tour, so the tour comes once.
    [Fact]
    public async Task Another_module_gets_each_tour_once_in_which_the_user_reached_a_key_point_in_the_period()
    {
        var run = TourExecutionSeed.SixthExplorerCompletedTheOldTown;
        var reachedAt = run.Completions.Select(completion => completion.ReachedAt).ToList();
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tourIds = await explorationApi.GetToursWithReachedKeyPointsAsync(
            run.TouristId, reachedAt.Min().AddMinutes(-1), reachedAt.Max().AddMinutes(1));

        tourIds.Should().Equal(run.TourId);
    }

    // The period ends before the run, and the end of a period is not part of it.
    [Fact]
    public async Task Another_module_gets_no_tours_for_a_period_that_ends_before_the_key_points_were_reached()
    {
        var run = TourExecutionSeed.SixthExplorerCompletedTheOldTown;
        var firstReachedAt = run.Completions.Min(completion => completion.ReachedAt);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tourIds = await explorationApi.GetToursWithReachedKeyPointsAsync(
            run.TouristId, firstReachedAt.AddDays(-30), firstReachedAt.AddSeconds(-1));

        tourIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Another_module_gets_no_completed_tours_for_a_user_whose_runs_are_active_or_abandoned()
    {
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var completed = await explorationApi.GetCompletedToursAsync(TourExecutionSeed.ThirdExplorerActiveOnTheOldTown.TouristId);

        completed.Should().BeEmpty();
    }

    [Fact]
    public async Task Another_module_learns_where_published_tours_start()
    {
        Tour[] tours = [TourSeed.PublishedVineyards, TourSeed.PublishedMonasteries, TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint];
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var locations = await explorationApi.GetTourStartLocationsAsync(tours.Select(tour => tour.Id).ToList());

        locations.Should().BeEquivalentTo(tours.Select(tour => new TourStartLocation(
            tour.Id, tour.KeyPoints[0].Location.Latitude, tour.KeyPoints[0].Location.Longitude)));
    }

    [Fact]
    public async Task Another_module_gets_no_start_for_a_tour_whose_first_key_point_is_hidden_before_purchase()
    {
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var locations = await explorationApi.GetTourStartLocationsAsync([TourSeed.PublishedLakesWithHiddenStart.Id]);

        locations.Should().BeEmpty();
    }

    [Theory]
    [InlineData(TourStatus.Draft)]
    [InlineData(TourStatus.Archived)]
    public async Task Another_module_gets_no_start_for_a_tour_that_is_not_published(TourStatus status)
    {
        var tour = TourSeed.All.First(tour => tour.Status == status && tour.KeyPoints.Count > 0 && tour.KeyPoints[0].VisibleWithoutPurchase);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var locations = await explorationApi.GetTourStartLocationsAsync([tour.Id]);

        locations.Should().BeEmpty();
    }

    [Fact]
    public async Task Another_module_gets_no_start_for_a_tour_that_does_not_exist()
    {
        var tour = TourSeed.PublishedVineyards;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var locations = await explorationApi.GetTourStartLocationsAsync([tour.Id, Guid.NewGuid()]);

        locations.Should().Equal(new TourStartLocation(tour.Id, tour.KeyPoints[0].Location.Latitude, tour.KeyPoints[0].Location.Longitude));
    }

    [Fact]
    public async Task A_tour_started_before_the_period_and_completed_in_it_counts_only_as_completed()
    {
        Factory.Reseed<ExplorationDbContext>([.. TourSeed.All, .. TourActivitySeed.All]);
        var today = DateOnly.FromDateTime(TourActivitySeed.StartedLongAgoCompletedToday.EndedAt!.Value);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var activity = await explorationApi.GetDailyTourActivityAsync(today, today);

        activity.Should().Equal(new DailyTourActivity(today, StartedTours: 1, CompletedTours: 1));
    }

    [Fact]
    public async Task Another_module_learns_the_first_start_and_the_first_completed_run_of_a_tour_abandoned_before()
    {
        Factory.Reseed<ExplorationDbContext>([.. TourSeed.All, .. TourRunSeed.All]);
        var completed = TourRunSeed.CompletedVineyards;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var times = await explorationApi.GetTourRunTimesAsync([new UserTour(completed.TouristId, completed.TourId)]);

        times.Should().Equal(new TourRunTimes(
            completed.TouristId,
            completed.TourId,
            TourRunSeed.AbandonedRunStartedAt,
            TourRunSeed.CompletedRunStartedAt,
            TourRunSeed.CompletedRunEndedAt));
    }

    [Fact]
    public async Task Another_module_learns_when_each_user_first_completed_each_tour()
    {
        Factory.Reseed<ExplorationDbContext>([.. TourSeed.All, .. TourRunSeed.All]);
        var completed = TourRunSeed.CompletedVineyards;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var completions = await explorationApi.GetAllTourCompletionsAsync();

        completions.Should().Equal(new TourCompletion(completed.TouristId, completed.TourId, TourRunSeed.CompletedRunEndedAt));
    }

    [Fact]
    public async Task Another_module_gets_no_times_for_a_tour_never_started_and_no_runs_it_did_not_ask_for()
    {
        Factory.Reseed<ExplorationDbContext>([.. TourSeed.All, .. TourRunSeed.All]);
        var started = new UserTour(TourRunSeed.CompletedVineyards.TouristId, TourRunSeed.CompletedVineyards.TourId);
        var neverStarted = new UserTour(WellKnownUsers.SeventhExplorer, TourRunSeed.ActiveOnTheMonasteries.TourId);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var times = await explorationApi.GetTourRunTimesAsync([started, neverStarted]);

        times.Select(time => new UserTour(time.UserId, time.TourId)).Should().BeEquivalentTo([started, neverStarted]);
        times.Should().Contain(new TourRunTimes(neverStarted.UserId, neverStarted.TourId, null, null, null));
    }

    // The texts match an archived tour, and a published tour together with drafts.
    [Theory]
    [InlineData("sALa")]
    [InlineData("eTNj")]
    public async Task Another_module_finds_published_and_archived_tours_but_no_drafts_by_part_of_the_name_ignoring_case(string text)
    {
        var expected = TourSeed.All
            .Where(tour => tour.Status != TourStatus.Draft)
            .Where(tour => tour.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Select(tour => (tour.Id, tour.Name, tour.Status.ToString()));
        var day = DateOnly.FromDateTime(TourPeriodRunSeed.FirstDay);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.SearchTourRunCountsAsync(text, day, day);

        tours.Select(tour => (tour.TourId, tour.Name, tour.Status.ToString())).Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Users_who_started_a_tour_in_the_period_count_once_and_a_run_started_before_it_does_not_count()
    {
        Factory.Reseed<ExplorationDbContext>([.. TourSeed.All, .. TourPeriodRunSeed.All]);
        var vineyards = TourSeed.PublishedVineyards;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.SearchTourRunCountsAsync(
            vineyards.Name, DateOnly.FromDateTime(TourPeriodRunSeed.FirstDay), DateOnly.FromDateTime(TourPeriodRunSeed.LastDay));

        tours.Should().Equal(new TourRunCounts(
            vineyards.Id, vineyards.Name, TourPublicationStatus.Published, StartedUsers: 3, CompletedUsers: 2));
    }
}

using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Recommendations.Contracts;
using Recommendations.Core.GraphBuilding;
using Recommendations.Infrastructure.Persistence;
using Recommendations.Tests.Integration.Seeds;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Recommendations.Tests.Integration;

// Other modules reach Recommendations only through IRecommendationsApi, so the contract is tested
// the way they call it: resolved from the host's container, one call per test.
public class RecommendationsApiTests : BaseIntegrationTest
{
    public RecommendationsApiTests(RecommendationsApiFactory factory) : base(factory) { }

    [Neo4jFact]
    public async Task Person_with_more_shared_links_comes_before_a_person_with_fewer()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var lookup = await recommendationsApi.GetUserCandidatesAsync(WellKnownUsers.Explorer);

        lookup.Should().BeEquivalentTo(
            UserCandidateLookup.Available(
            [
                new UserCandidate(WellKnownUsers.SixthExplorer, true, 2, [LinkStubSeed.SharedClubId]),
                new UserCandidate(WellKnownUsers.FifthExplorer, true, null, [])
            ]),
            options => options.WithStrictOrdering());
    }

    [Neo4jFact]
    public async Task Dismissed_person_is_not_a_candidate_even_after_the_links_are_rebuilt()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        var graphBuildingService = scope.ServiceProvider.GetRequiredService<GraphBuildingService>();
        await graphBuildingService.RebuildAsync();
        await recommendationsApi.DismissUserAsync(WellKnownUsers.Explorer, WellKnownUsers.SixthExplorer);
        await graphBuildingService.RebuildAsync();

        var lookup = await recommendationsApi.GetUserCandidatesAsync(WellKnownUsers.Explorer);

        lookup.Candidates.Select(candidate => candidate.UserId).Should().Equal(WellKnownUsers.FifthExplorer);
    }

    [Neo4jFact]
    public async Task Only_the_first_tour_a_user_completed_after_a_tour_counts_as_the_next_one()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var lookup = await recommendationsApi.GetTourCandidatesAsync(WellKnownUsers.Explorer, TourLinkStubSeed.FortressId);

        lookup.CommonNextTours.Should().Equal(new CommonNextTour(TourLinkStubSeed.VineyardsId, 3));
    }

    [Neo4jFact]
    public async Task Path_with_the_more_frequent_weaker_step_comes_first_and_no_path_returns_to_its_start()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var lookup = await recommendationsApi.GetTourPathsAsync(TourLinkStubSeed.ParkId);

        lookup.Paths.Should().Equal(
            new TourPath(TourLinkStubSeed.BridgeId, TourLinkStubSeed.TowerId),
            new TourPath(TourLinkStubSeed.MillId, TourLinkStubSeed.TowerId));
    }

    [Neo4jFact]
    public async Task Dismissed_tour_stays_dismissed_after_the_links_are_rebuilt()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        var graphBuildingService = scope.ServiceProvider.GetRequiredService<GraphBuildingService>();
        await graphBuildingService.RebuildAsync();
        await recommendationsApi.DismissTourAsync(WellKnownUsers.Explorer, TourLinkStubSeed.MonasteriesId);
        await graphBuildingService.RebuildAsync();

        var lookup = await recommendationsApi.GetTourCandidatesAsync(WellKnownUsers.Explorer, TourLinkStubSeed.FortressId);

        lookup.DismissedTourIds.Should().Equal(TourLinkStubSeed.MonasteriesId);
        lookup.PopularTourIds.Should().Equal(TourLinkStubSeed.LakesId);
    }

    [Neo4jFact]
    public async Task Person_who_opted_out_is_not_suggested_to_others()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        await recommendationsApi.OptOutAsync(WellKnownUsers.SixthExplorer);

        var lookup = await recommendationsApi.GetUserCandidatesAsync(WellKnownUsers.Explorer);

        lookup.Candidates.Select(candidate => candidate.UserId).Should().Equal(WellKnownUsers.FifthExplorer);
    }

    [Neo4jFact]
    public async Task Person_who_opted_out_still_gets_their_own_suggestions()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        await recommendationsApi.OptOutAsync(WellKnownUsers.Explorer);

        var lookup = await recommendationsApi.GetUserCandidatesAsync(WellKnownUsers.Explorer);

        lookup.Candidates.Select(candidate => candidate.UserId).Should()
            .Equal(WellKnownUsers.SixthExplorer, WellKnownUsers.FifthExplorer);
    }

    // Without FourthExplorer, everyone Explorer follows also follows SixthExplorer, so the number of
    // shared follows is hidden as well.
    [Neo4jFact]
    public async Task Person_linked_only_through_someone_who_opted_out_is_not_suggested()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        await recommendationsApi.OptOutAsync(WellKnownUsers.FourthExplorer);

        var lookup = await recommendationsApi.GetUserCandidatesAsync(WellKnownUsers.Explorer);

        lookup.Should().BeEquivalentTo(UserCandidateLookup.Available(
            [new UserCandidate(WellKnownUsers.SixthExplorer, true, null, [LinkStubSeed.SharedClubId])]));
    }

    [Neo4jFact]
    public async Task Next_tour_taken_by_three_users_of_whom_one_opted_out_is_not_common()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        await recommendationsApi.OptOutAsync(WellKnownUsers.FourthExplorer);

        var lookup = await recommendationsApi.GetTourCandidatesAsync(WellKnownUsers.Explorer, TourLinkStubSeed.FortressId);

        lookup.Status.Should().Be(TourLookupStatus.Available);
        lookup.CommonNextTours.Should().BeEmpty();
    }

    [Neo4jFact]
    public async Task Person_who_opted_in_again_is_suggested_to_others()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        await recommendationsApi.OptOutAsync(WellKnownUsers.SixthExplorer);
        await recommendationsApi.OptInAsync(WellKnownUsers.SixthExplorer);

        var lookup = await recommendationsApi.GetUserCandidatesAsync(WellKnownUsers.Explorer);

        lookup.Candidates.Select(candidate => candidate.UserId).Should()
            .Equal(WellKnownUsers.SixthExplorer, WellKnownUsers.FifthExplorer);
    }

    [Neo4jFact]
    public async Task Connection_through_a_single_followed_person_is_found_without_the_number()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer);

        connection.Should().Be(UserConnectionLookup.SharedFollows(null));
    }

    [Neo4jFact]
    public async Task Connection_through_two_of_three_followed_people_is_found_with_their_number()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, WellKnownUsers.SixthExplorer);

        connection.Should().Be(UserConnectionLookup.SharedFollows(2));
    }

    [Neo4jFact]
    public async Task Direct_follow_is_not_a_connection()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);

        connection.Should().Be(UserConnectionLookup.None());
    }

    [Neo4jFact]
    public async Task Connection_through_three_people_is_found()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, WellKnownUsers.NinthExplorer);

        connection.Should().Be(UserConnectionLookup.Distant());
    }

    [Neo4jFact]
    public async Task Connection_through_four_people_is_not_found()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, LinkStubSeed.PersonBehindNinthExplorerId);

        connection.Should().Be(UserConnectionLookup.None());
    }

    [Neo4jFact]
    public async Task Shared_club_and_follows_in_the_opposite_direction_are_not_a_connection()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.SixthExplorer, WellKnownUsers.Explorer);

        connection.Should().Be(UserConnectionLookup.None());
    }

    [Neo4jFact]
    public async Task Connection_does_not_go_through_a_person_who_opted_out()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        await recommendationsApi.OptOutAsync(WellKnownUsers.FourthExplorer);

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer);

        connection.Should().Be(UserConnectionLookup.None());
    }

    [Neo4jFact]
    public async Task Connection_does_not_lead_to_a_person_who_opted_out()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();
        await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        await recommendationsApi.OptOutAsync(WellKnownUsers.FifthExplorer);

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer);

        connection.Should().Be(UserConnectionLookup.None());
    }

    [Fact]
    public async Task User_who_never_chose_has_not_opted_out()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();

        var settings = await recommendationsApi.GetSettingsAsync(WellKnownUsers.Explorer);

        settings.HasOptedOut.Should().BeFalse();
    }

    [Fact]
    public async Task Candidates_are_unavailable_when_the_graph_cannot_be_reached()
    {
        // Nothing listens on port 1, so the connection is refused before any password is sent.
        using var factory = Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Neo4j:Uri", "bolt://localhost:1")
            .UseSetting("Neo4j:Password", "not-used"));
        using var scope = factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();

        var lookup = await recommendationsApi.GetUserCandidatesAsync(WellKnownUsers.Explorer);

        lookup.Status.Should().Be(UserCandidateLookupStatus.Unavailable);
    }

    [Fact]
    public async Task Connection_is_unavailable_when_the_graph_cannot_be_reached()
    {
        // Nothing listens on port 1, so the connection is refused before any password is sent.
        using var factory = Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Neo4j:Uri", "bolt://localhost:1")
            .UseSetting("Neo4j:Password", "not-used"));
        using var scope = factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();

        var connection = await recommendationsApi.GetUserConnectionAsync(WellKnownUsers.Explorer, WellKnownUsers.SixthExplorer);

        connection.Should().Be(UserConnectionLookup.Unavailable());
    }

    [Fact]
    public async Task Dismissed_person_is_saved_next_to_those_dismissed_before()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();

        await recommendationsApi.DismissUserAsync(WellKnownUsers.SecondExplorer, WellKnownUsers.FourthExplorer);

        using var assertContext = Factory.CreateContext<RecommendationsDbContext>();
        assertContext.RecommendationPreferences
            .Single(preferences => preferences.UserId == WellKnownUsers.SecondExplorer)
            .DismissedUserIds.Should().BeEquivalentTo([WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer]);
    }

    [Fact]
    public async Task User_who_dismisses_themselves_is_rejected_and_nothing_is_saved()
    {
        using var scope = Factory.Services.CreateScope();
        var recommendationsApi = scope.ServiceProvider.GetRequiredService<IRecommendationsApi>();

        var dismissing = () => recommendationsApi.DismissUserAsync(WellKnownUsers.Explorer, WellKnownUsers.Explorer);

        await dismissing.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<RecommendationsDbContext>();
        assertContext.RecommendationPreferences.Should()
            .NotContain(preferences => preferences.UserId == WellKnownUsers.Explorer);
    }
}

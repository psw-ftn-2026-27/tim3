using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourSuggesting;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSuggesting;

public class TourSuggestingQueryTests : BaseIntegrationTest
{
    private const string NextTourUrl = "/api/exploration/tour-suggestions/after-execution";

    public TourSuggestingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_gets_the_most_common_next_tour_with_the_number_of_users_and_a_path()
    {
        var execution = TourExecutionSeed.SixthExplorerCompletedTheOldTown;
        var suggested = TourSeed.PublishedVineyards;
        var second = TourSeed.PublishedMonasteries;
        var third = TourSeed.PublishedPaidLiman;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var nextTour = await client.GetFromJsonAsync<NextTourDto>($"{NextTourUrl}/{execution.Id}", JsonOptions);

        nextTour.Should().BeEquivalentTo(
            NextTourDto.Suggested(new TourSuggestionDto(
                suggested.Id,
                suggested.Name,
                NextTourReason.CommonNext,
                5,
                [
                    new TourNameDto(suggested.Id, suggested.Name),
                    new TourNameDto(second.Id, second.Name),
                    new TourNameDto(third.Id, third.Name)
                ])),
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Path_with_a_tour_the_tourist_already_bought_is_not_shown()
    {
        var execution = TourExecutionSeed.TouristWhoBoughtTheGalleriesCompletedTheOldTown;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var nextTour = await client.GetFromJsonAsync<NextTourDto>($"{NextTourUrl}/{execution.Id}", JsonOptions);

        nextTour!.Suggestion!.TourId.Should().Be(TourSeed.PublishedMonasteries.Id);
        nextTour.Suggestion.Path.Should().BeEmpty();
    }

    [Fact]
    public async Task Tourist_is_told_that_suggestions_are_unavailable_when_the_graph_is_unavailable()
    {
        var execution = TourExecutionSeed.TouristCompletedTheStrand;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var nextTour = await client.GetFromJsonAsync<NextTourDto>($"{NextTourUrl}/{execution.Id}", JsonOptions);

        nextTour.Should().Be(NextTourDto.Unavailable());
    }

    [Fact]
    public async Task Tourist_still_gets_the_suggestion_when_only_the_paths_are_unavailable()
    {
        var execution = TourExecutionSeed.TouristWithoutAvailablePathsCompletedTheStrand;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var nextTour = await client.GetFromJsonAsync<NextTourDto>($"{NextTourUrl}/{execution.Id}", JsonOptions);

        nextTour!.Status.Should().Be(NextTourStatus.Suggested);
        nextTour.Suggestion!.TourId.Should().Be(TourSeed.PublishedPaidFortressGalleries.Id);
        nextTour.Suggestion.Path.Should().BeEmpty();
    }

    [Fact]
    public async Task Tourist_without_any_tour_left_is_told_there_is_no_suggestion()
    {
        var execution = TourExecutionSeed.TouristWithoutAnyTourLeftCompletedTheStrand;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var nextTour = await client.GetFromJsonAsync<NextTourDto>($"{NextTourUrl}/{execution.Id}", JsonOptions);

        nextTour.Should().Be(NextTourDto.NoSuggestion());
    }

    [Fact]
    public async Task Tourist_gets_no_suggestion_for_a_tour_someone_else_completed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");

        var response = await client.GetAsync($"{NextTourUrl}/{TourExecutionSeed.SixthExplorerCompletedTheOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tourist_gets_no_suggestion_for_a_tour_they_have_not_completed()
    {
        var execution = TourExecutionSeed.ThirdExplorerActiveOnTheOldTown;
        var client = Factory.CreateClientFor(execution.TouristId, "explorer");

        var response = await client.GetAsync($"{NextTourUrl}/{execution.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}

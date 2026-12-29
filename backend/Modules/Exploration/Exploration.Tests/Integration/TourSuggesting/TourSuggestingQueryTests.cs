using System.Net.Http.Json;
using Exploration.Application.TourSuggesting;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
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
}

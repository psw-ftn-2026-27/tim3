using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ExperienceProgress;
using Games.Domain.ExplorerExperiences;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ExperienceProgress;

public class ExperienceProgressQueryTests : BaseIntegrationTest
{
    public ExperienceProgressQueryTests(GamesApiFactory factory) : base(factory) { }

    // The gains of the sixth explorer from the seeds, oldest first; the seventh explorer solved the social challenge too.
    private static List<ExperienceGainDto> SixthExplorerGains()
    {
        var execution = SocialChallengeExecutionSeed.NoonOnTheSquareSolvedBySixthAndSeventhExplorer;
        return
        [
            new(ExperienceSource.LocationChallenge, LocationChallengeParticipationSeed.SixthExplorerSolvedTheFortress.ExperienceGained!.Value,
                LocationChallengeParticipationSeed.SixthExplorerSolvedTheFortress.SolvedAt!.Value),
            new(ExperienceSource.LocationChallenge, LocationChallengeParticipationSeed.SixthExplorerSolvedTheOldTown.ExperienceGained!.Value,
                LocationChallengeParticipationSeed.SixthExplorerSolvedTheOldTown.SolvedAt!.Value),
            new(ExperienceSource.SocialChallenge, execution.Participants
                .Single(participant => participant.ExplorerId == WellKnownUsers.SixthExplorer).ExperienceGained!.Value,
                execution.SolvedAt!.Value)
        ];
    }

    [Fact]
    public async Task Explorer_sees_the_current_title_and_the_title_history_of_their_own_participations_with_a_total_equal_to_the_sum_of_their_gains()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var gains = SixthExplorerGains();

        var progress = await client.GetFromJsonAsync<ExperienceProgressDto>("/api/games/experience/progress", JsonOptions);

        progress!.TotalExperience.Should().Be(gains.Sum(gain => gain.Experience));
        progress.CurrentTitle.Name.Should().Be("Wanderer");
        progress.TitleHistory.Select(reached => (reached.Name, reached.ReachedAt)).Should().Equal(
            ("Rookie", gains[0].GainedAt),
            ("Wanderer", gains[2].GainedAt));
    }

    [Fact]
    public async Task Experience_history_is_sorted_from_the_newest_gain_and_divided_into_pages()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var gains = SixthExplorerGains();

        var history = await client.GetFromJsonAsync<PageResult<ExperienceGainDto>>("/api/games/experience/history?page=1&pageSize=2", JsonOptions);

        history!.Items.Should().Equal(gains[2], gains[1]);
        history.TotalCount.Should().Be(gains.Count);
    }

    [Fact]
    public async Task Explorer_without_any_gain_or_saved_total_is_a_rookie_with_no_experience_and_no_title_history()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");

        var progress = await client.GetFromJsonAsync<ExperienceProgressDto>("/api/games/experience/progress", JsonOptions);

        progress!.TotalExperience.Should().Be(0);
        progress.CurrentTitle.Name.Should().Be("Rookie");
        progress.TitleHistory.Should().BeEmpty();
    }

    [Fact]
    public async Task Explorer_without_any_gain_has_an_empty_experience_history()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");

        var history = await client.GetFromJsonAsync<PageResult<ExperienceGainDto>>("/api/games/experience/history", JsonOptions);

        history!.Items.Should().BeEmpty();
        history.TotalCount.Should().Be(0);
    }
}

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ExperienceProgress;
using Games.Application.QuizPlaying;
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
                LocationChallengeParticipationSeed.SixthExplorerSolvedTheFortress.SolvedAt!.Value, null),
            new(ExperienceSource.LocationChallenge, LocationChallengeParticipationSeed.SixthExplorerSolvedTheOldTown.ExperienceGained!.Value,
                LocationChallengeParticipationSeed.SixthExplorerSolvedTheOldTown.SolvedAt!.Value, null),
            new(ExperienceSource.SocialChallenge, execution.Participants
                .Single(participant => participant.ExplorerId == WellKnownUsers.SixthExplorer).ExperienceGained!.Value,
                execution.SolvedAt!.Value, null)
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
    public async Task Experience_history_shows_a_competition_as_a_source_with_the_lobby_of_its_game()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysWinner, "explorer");
        var finishedAt = RaceSeed.FinishedBecejRace.ParticipantOf(RacingExplorers.YesterdaysWinner)!.FinishedAt!.Value;

        var history = await client.GetFromJsonAsync<PageResult<ExperienceGainDto>>("/api/games/experience/history", JsonOptions);

        var gain = history!.Items.Should().ContainSingle().Subject;
        gain.Source.Should().Be(ExperienceSource.Competition);
        gain.Experience.Should().Be(CompetitionSeed.ActiveBecejRace.Details.ExperienceGained);
        gain.GainedAt.Should().BeCloseTo(finishedAt, TimeSpan.FromMilliseconds(1));
        gain.LobbyId.Should().Be(LobbySeed.FinishedBecejLobby.Id);
    }

    [Fact]
    public async Task Experience_history_is_sorted_from_the_newest_gain_and_divided_into_pages()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var gains = SixthExplorerGains();

        var history = await client.GetFromJsonAsync<PageResult<ExperienceGainDto>>("/api/games/experience/history?page=1&pageSize=2", JsonOptions);

        var secondPage = await client.GetFromJsonAsync<PageResult<ExperienceGainDto>>("/api/games/experience/history?page=2&pageSize=2", JsonOptions);

        history!.Items.Should().Equal(gains[2], gains[1]);
        history.TotalCount.Should().Be(gains.Count);
        secondPage!.Items.Should().Equal(gains[0]);
        secondPage.TotalCount.Should().Be(gains.Count);
        history.Items.Concat(secondPage.Items).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Solving_a_quiz_adds_its_gain_to_the_experience_history_and_the_total_stays_equal_to_the_sum_of_the_history()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var participation = QuizParticipationSeed.SynagogueBeforeLastAnswerOfFirstPass;
        var lastQuestion = QuizSeed.PublishedSynagogueQuiz.Questions[2];
        var newExperience = QuizSeed.PublishedSynagogueQuiz.Details.ExperiencePoints * 2 / 3;
        var historyBefore = await client.GetFromJsonAsync<PageResult<ExperienceGainDto>>("/api/games/experience/history?pageSize=100", JsonOptions);

        var response = await client.PostAsJsonAsync($"/api/games/quizzes/{participation.QuizId}/answers",
            new SubmitAnswerDto(lastQuestion.Id, 0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var progress = await client.GetFromJsonAsync<ExperienceProgressDto>("/api/games/experience/progress", JsonOptions);
        var history = await client.GetFromJsonAsync<PageResult<ExperienceGainDto>>("/api/games/experience/history?pageSize=100", JsonOptions);
        history!.TotalCount.Should().Be(historyBefore!.TotalCount + 1);
        history.Items[0].Source.Should().Be(ExperienceSource.Quiz);
        history.Items[0].Experience.Should().Be(newExperience);
        progress!.TotalExperience.Should().Be(history.Items.Sum(gain => gain.Experience));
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

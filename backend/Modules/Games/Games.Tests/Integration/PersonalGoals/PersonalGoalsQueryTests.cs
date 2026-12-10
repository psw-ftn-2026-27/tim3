using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PersonalGoals;
using Games.Domain.PersonalGoals;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PersonalGoals;

public class PersonalGoalsQueryTests : BaseIntegrationTest
{
    public PersonalGoalsQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sees_progress_derived_from_their_solvings_of_all_three_kinds_and_a_fulfilled_goal_in_the_history_with_its_fulfilment_time()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var quiz = QuizParticipationSeed.SolvedDanubeParkWithTwoCorrect;
        var locationChallenge = LocationChallengeParticipationSeed.ExplorerSolvedTheOldTown;
        var socialChallenge = SocialChallengeExecutionSeed.NoonOnTheSquareSolvedByExplorerAndSecondExplorer;
        var socialChallengeExperience = socialChallenge.Participants
            .Single(participant => participant.ExplorerId == WellKnownUsers.Explorer).ExperienceGained!.Value;

        var goals = await client.GetFromJsonAsync<PersonalGoalsDto>("/api/games/personal-goals", JsonOptions);

        goals!.Active.Single(goal => goal.Id == PersonalGoalSeed.ExplorerCollectingExperience.Id).Progress
            .Should().Be(quiz.ExperienceGained!.Value + locationChallenge.ExperienceGained!.Value + socialChallengeExperience);
        goals.Active.Single(goal => goal.Id == PersonalGoalSeed.ExplorerSolvingQuizzes.Id).Progress.Should().Be(1);
        goals.Active.Single(goal => goal.Id == PersonalGoalSeed.ExplorerSolvingLocationChallenges.Id).Progress.Should().Be(1);
        var fulfilled = goals.History.Single(goal => goal.Id == PersonalGoalSeed.ExplorerFulfilledSolvingASocialChallenge.Id);
        fulfilled.Status.Should().Be(PersonalGoalStatus.Fulfilled);
        fulfilled.Progress.Should().Be(1);
        fulfilled.FulfilledAt.Should().Be(socialChallenge.SolvedAt);
        goals.History.Single(goal => goal.Id == PersonalGoalSeed.ExplorerExpiredCollectingExperience.Id).Status
            .Should().Be(PersonalGoalStatus.Expired);
    }

    [Fact]
    public async Task Active_goals_are_ordered_by_the_nearest_deadline_and_the_history_by_the_latest_end()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var goals = await client.GetFromJsonAsync<PersonalGoalsDto>("/api/games/personal-goals", JsonOptions);

        goals!.Active.Select(goal => goal.Id).Should().Equal(
            PersonalGoalSeed.ExplorerSolvingQuizzes.Id,
            PersonalGoalSeed.ExplorerSolvingLocationChallenges.Id,
            PersonalGoalSeed.ExplorerCollectingExperience.Id);
        goals.History.Select(goal => goal.Id).Should().Equal(
            PersonalGoalSeed.ExplorerFulfilledSolvingASocialChallenge.Id,
            PersonalGoalSeed.ExplorerExpiredCollectingExperience.Id);
    }

    [Fact]
    public async Task Statistics_show_the_fulfilled_share_of_the_ended_goals_of_each_type_and_the_average_fulfilment_time_in_hours()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var fulfilled = PersonalGoalSeed.ExplorerFulfilledSolvingASocialChallenge;
        var fulfilledAt = SocialChallengeExecutionSeed.NoonOnTheSquareSolvedByExplorerAndSecondExplorer.SolvedAt!.Value;

        var goals = await client.GetFromJsonAsync<PersonalGoalsDto>("/api/games/personal-goals", JsonOptions);

        goals!.Statistics.ByType.Should().BeEquivalentTo(new[]
        {
            new GoalTypeStatisticsDto(PersonalGoalType.CollectExperience, 0),
            new GoalTypeStatisticsDto(PersonalGoalType.SolveChallenges, 100)
        });
        goals.Statistics.AverageFulfillmentHours.Should().BeApproximately((fulfilledAt - fulfilled.CreatedAt).TotalHours, 0.001);
    }

    [Fact]
    public async Task Explorer_does_not_see_the_goals_of_another_explorer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var ownGoalIds = PersonalGoalSeed.All
            .Where(goal => goal.ExplorerId == WellKnownUsers.Explorer)
            .Select(goal => goal.Id);

        var goals = await client.GetFromJsonAsync<PersonalGoalsDto>("/api/games/personal-goals", JsonOptions);

        goals!.Active.Concat(goals.History).Select(goal => goal.Id).Should().BeEquivalentTo(ownGoalIds);
    }
}

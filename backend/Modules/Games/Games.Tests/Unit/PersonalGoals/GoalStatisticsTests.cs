using FluentAssertions;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class GoalStatisticsTests
{
    private static readonly DateTime SetAt = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static PersonalGoal CreateExperienceGoal(int targetValue, DateTime deadline) =>
        new(WellKnownUsers.Explorer, PersonalGoalType.CollectExperience, null, targetValue, deadline, SetAt);

    private static PersonalGoal CreateLocationChallengeGoal(int targetValue, DateTime deadline) =>
        new(WellKnownUsers.Explorer, PersonalGoalType.SolveChallenges, ExperienceSource.LocationChallenge, targetValue, deadline, SetAt);

    [Fact]
    public void Statistics_take_the_share_of_fulfilled_goals_per_type_from_fulfilled_and_expired_goals_and_the_average_time_only_from_fulfilled_ones()
    {
        List<PersonalGoal> goals =
        [
            CreateExperienceGoal(40, Now.AddDays(10)),
            CreateExperienceGoal(1000, Now.AddDays(-1)),
            CreateExperienceGoal(1000, Now.AddDays(10)),
            CreateLocationChallengeGoal(1, Now.AddDays(10))
        ];
        List<ExperienceGain> gains =
        [
            new(ExperienceSource.Quiz, 40, SetAt.AddDays(1)),
            new(ExperienceSource.LocationChallenge, 150, SetAt.AddDays(3))
        ];

        var statistics = new GoalStatistics().For(goals, gains, Now);

        statistics.FulfilledPercentageByType[PersonalGoalType.CollectExperience].Should().Be(50);
        statistics.FulfilledPercentageByType[PersonalGoalType.SolveChallenges].Should().Be(100);
        statistics.AverageFulfillmentTime.Should().Be(TimeSpan.FromDays(2));
    }

    [Fact]
    public void Statistics_without_fulfilled_or_expired_goals_have_no_values()
    {
        List<PersonalGoal> goals = [CreateExperienceGoal(1000, Now.AddDays(10)), CreateLocationChallengeGoal(5, Now.AddDays(10))];

        var statistics = new GoalStatistics().For(goals, [], Now);

        statistics.FulfilledPercentageByType[PersonalGoalType.CollectExperience].Should().BeNull();
        statistics.FulfilledPercentageByType[PersonalGoalType.SolveChallenges].Should().BeNull();
        statistics.AverageFulfillmentTime.Should().BeNull();
    }
}

using FluentAssertions;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class GoalSettingTests
{
    private static readonly DateTime SetAt = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static PersonalGoal CreateActiveGoal() =>
        new(WellKnownUsers.Explorer, PersonalGoalType.CollectExperience, null, 1000, Now.AddDays(30), SetAt);

    private static PersonalGoal CreateExpiredGoal() =>
        new(WellKnownUsers.Explorer, PersonalGoalType.CollectExperience, null, 1000, Now.AddDays(-1), SetAt);

    private static PersonalGoal CreateFulfilledGoal() =>
        new(WellKnownUsers.Explorer, PersonalGoalType.SolveChallenges, ExperienceSource.Quiz, 1, Now.AddDays(30), SetAt);

    private static PersonalGoal SetNewGoal(List<PersonalGoal> explorerGoals, List<ExperienceGain> gains) =>
        new GoalSetting().Set(WellKnownUsers.Explorer, PersonalGoalType.CollectExperience, null, 500, Now.AddDays(7),
            explorerGoals, gains, Now);

    [Fact]
    public void Explorer_with_five_active_goals_cannot_set_a_sixth()
    {
        List<PersonalGoal> explorerGoals = [CreateActiveGoal(), CreateActiveGoal(), CreateActiveGoal(), CreateActiveGoal(), CreateActiveGoal()];

        var setting = () => SetNewGoal(explorerGoals, []);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Fulfilled_and_expired_goals_do_not_take_one_of_the_five_places()
    {
        List<PersonalGoal> explorerGoals =
            [CreateActiveGoal(), CreateActiveGoal(), CreateActiveGoal(), CreateActiveGoal(), CreateExpiredGoal(), CreateFulfilledGoal()];
        List<ExperienceGain> gains = [new(ExperienceSource.Quiz, 40, SetAt.AddDays(1))];

        var goal = SetNewGoal(explorerGoals, gains);

        goal.ExplorerId.Should().Be(WellKnownUsers.Explorer);
        goal.CreatedAt.Should().Be(Now);
        goal.TargetValue.Should().Be(500);
    }
}

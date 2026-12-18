using FluentAssertions;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class PersonalGoalTests
{
    private static readonly DateTime CreatedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Deadline = new(2026, 12, 31, 10, 0, 0, DateTimeKind.Utc);

    private static PersonalGoal CreateGoal(PersonalGoalType type, ExperienceSource? challengeType, int targetValue) =>
        new(WellKnownUsers.Explorer, type, challengeType, targetValue, Deadline, CreatedAt);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Goal_does_not_accept_a_target_value_that_is_not_greater_than_zero(int targetValue)
    {
        var setting = () => CreateGoal(PersonalGoalType.CollectExperience, null, targetValue);

        setting.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Goal_does_not_accept_a_deadline_that_is_not_after_the_moment_it_is_set(int daysAfterSetting)
    {
        var setting = () => new PersonalGoal(WellKnownUsers.Explorer, PersonalGoalType.CollectExperience, null, 100,
            CreatedAt.AddDays(daysAfterSetting), CreatedAt);

        setting.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(PersonalGoalType.SolveChallenges, null)]
    [InlineData(PersonalGoalType.CollectExperience, ExperienceSource.Quiz)]
    public void Goal_does_not_accept_a_challenge_type_that_does_not_match_its_type(PersonalGoalType type, ExperienceSource? challengeType)
    {
        var setting = () => CreateGoal(type, challengeType, 3);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Progress_counts_only_gains_after_the_goal_was_set_and_at_the_latest_at_the_deadline()
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 1000);
        List<ExperienceGain> gains =
        [
            new(ExperienceSource.Quiz, 10, CreatedAt.AddMinutes(-1)),
            new(ExperienceSource.Quiz, 20, CreatedAt),
            new(ExperienceSource.Quiz, 40, CreatedAt.AddMinutes(1)),
            new(ExperienceSource.Quiz, 80, Deadline),
            new(ExperienceSource.Quiz, 160, Deadline.AddMinutes(1))
        ];

        var progress = goal.Progress(gains);

        progress.Should().Be(120);
    }

    [Fact]
    public void Goal_to_collect_experience_sums_the_experience_of_every_kind_of_challenge()
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 1000);
        List<ExperienceGain> gains =
        [
            new(ExperienceSource.Quiz, 40, CreatedAt.AddDays(1)),
            new(ExperienceSource.LocationChallenge, 150, CreatedAt.AddDays(2)),
            new(ExperienceSource.SocialChallenge, 0, CreatedAt.AddDays(3)),
            new(ExperienceSource.SocialChallenge, 200, CreatedAt.AddDays(4))
        ];

        var progress = goal.Progress(gains);

        progress.Should().Be(390);
    }

    [Fact]
    public void Goal_to_solve_challenges_counts_only_solvings_of_its_kind_including_those_without_experience()
    {
        var goal = CreateGoal(PersonalGoalType.SolveChallenges, ExperienceSource.SocialChallenge, 10);
        List<ExperienceGain> gains =
        [
            new(ExperienceSource.Quiz, 40, CreatedAt.AddDays(1)),
            new(ExperienceSource.SocialChallenge, 200, CreatedAt.AddDays(2)),
            new(ExperienceSource.LocationChallenge, 150, CreatedAt.AddDays(3)),
            new(ExperienceSource.SocialChallenge, 0, CreatedAt.AddDays(4))
        ];

        var progress = goal.Progress(gains);

        progress.Should().Be(2);
    }

    [Fact]
    public void Goal_is_fulfilled_at_the_gain_that_reached_or_passed_the_target_and_later_gains_do_not_change_its_progress()
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 100);
        List<ExperienceGain> gains =
        [
            new(ExperienceSource.Quiz, 40, CreatedAt.AddDays(1)),
            new(ExperienceSource.LocationChallenge, 150, CreatedAt.AddDays(2)),
            new(ExperienceSource.Quiz, 40, CreatedAt.AddDays(3))
        ];

        var progress = goal.Progress(gains);

        progress.Should().Be(190);
        goal.FulfilledAt(gains).Should().Be(CreatedAt.AddDays(2));
        goal.StatusAt(gains, Deadline.AddDays(1)).Should().Be(PersonalGoalStatus.Fulfilled);
    }

    [Theory]
    [InlineData(0, PersonalGoalStatus.Active)]
    [InlineData(1, PersonalGoalStatus.Expired)]
    public void Goal_not_fulfilled_is_still_active_at_its_deadline_and_expired_after_it(int minutesAfterDeadline,
        PersonalGoalStatus expectedStatus)
    {
        var goal = CreateGoal(PersonalGoalType.SolveChallenges, ExperienceSource.Quiz, 2);
        List<ExperienceGain> gains = [new(ExperienceSource.Quiz, 40, CreatedAt.AddDays(1))];

        var status = goal.StatusAt(gains, Deadline.AddMinutes(minutesAfterDeadline));

        status.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(100, -60)]
    [InlineData(0, 1)]
    public void Fulfilled_or_expired_goal_cannot_be_edited(int gainedExperience, int minutesAfterDeadline)
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 100);
        List<ExperienceGain> gains = [new(ExperienceSource.Quiz, gainedExperience, CreatedAt.AddDays(1))];
        var now = Deadline.AddMinutes(minutesAfterDeadline);

        var editing = () => goal.Edit(200, now.AddDays(7), gains, now);

        editing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(100, -60)]
    [InlineData(0, 1)]
    public void Fulfilled_or_expired_goal_cannot_be_deleted(int gainedExperience, int minutesAfterDeadline)
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 100);
        List<ExperienceGain> gains = [new(ExperienceSource.Quiz, gainedExperience, CreatedAt.AddDays(1))];
        var now = Deadline.AddMinutes(minutesAfterDeadline);

        var deletion = () => goal.EnsureCanBeDeleted(gains, now);

        deletion.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, -5)]
    [InlineData(40, 39)]
    public void Edited_goal_does_not_accept_a_target_value_not_greater_than_zero_or_less_than_its_progress(
        int gainedExperience, int targetValue)
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 100);
        List<ExperienceGain> gains = [new(ExperienceSource.Quiz, gainedExperience, CreatedAt.AddDays(1))];
        var now = CreatedAt.AddDays(2);

        var editing = () => goal.Edit(targetValue, Deadline, gains, now);

        editing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Edited_goal_does_not_accept_a_deadline_that_is_not_after_the_moment_of_the_edit(int minutesAfterEdit)
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 100);
        var now = CreatedAt.AddDays(2);

        var editing = () => goal.Edit(200, now.AddMinutes(minutesAfterEdit), [], now);

        editing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Goal_whose_target_value_is_raised_above_its_progress_stays_active()
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 100);
        List<ExperienceGain> gains = [new(ExperienceSource.Quiz, 40, CreatedAt.AddDays(1))];
        var now = CreatedAt.AddDays(2);

        goal.Edit(200, Deadline, gains, now);

        goal.StatusAt(gains, now).Should().Be(PersonalGoalStatus.Active);
        goal.TargetValue.Should().Be(200);
    }

    [Fact]
    public void Goal_whose_target_value_is_edited_to_its_progress_is_fulfilled_at_the_moment_of_the_edit()
    {
        var goal = CreateGoal(PersonalGoalType.CollectExperience, null, 100);
        List<ExperienceGain> gains = [new(ExperienceSource.Quiz, 40, CreatedAt.AddDays(1))];
        var now = CreatedAt.AddDays(2);

        goal.Edit(40, Deadline, gains, now);

        goal.StatusAt(gains, now).Should().Be(PersonalGoalStatus.Fulfilled);
        goal.FulfilledAt(gains).Should().Be(now);
    }
}

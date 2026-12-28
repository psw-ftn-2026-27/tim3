using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.OutingParticipations;
using Xunit;

namespace Social.Tests.Unit.OutingParticipations;

public class OutingParticipationTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    private static OutingParticipation CreateParticipation() => new(Guid.NewGuid(), WellKnownUsers.ThirdExplorer);

    [Fact]
    public void Member_answers_again_after_a_wrong_answer()
    {
        var participation = CreateParticipation();
        participation.RecordAnswer(Today, false);

        participation.RecordAnswer(Today, true);

        participation.Progress.Single().IsSolved.Should().BeTrue();
    }

    [Fact]
    public void Solved_puzzle_is_not_answered_again()
    {
        var participation = CreateParticipation();
        participation.RecordAnswer(Today, true);

        var answering = () => participation.RecordAnswer(Today, false);

        answering.Should().Throw<DomainException>();
        participation.Progress.Single().IsSolved.Should().BeTrue();
    }

    [Fact]
    public void Two_wrong_answers_and_a_correct_one_give_a_solved_puzzle_with_two_wrong_attempts()
    {
        var participation = CreateParticipation();
        participation.RecordAnswer(Today, false);
        participation.RecordAnswer(Today, false);

        participation.RecordAnswer(Today, true);

        var progress = participation.Progress.Single();
        progress.HasAttempted.Should().BeTrue();
        progress.IsSolved.Should().BeTrue();
        progress.WrongAttempts.Should().Be(2);
    }

    [Fact]
    public void Member_who_opened_todays_parcel_is_not_invited()
    {
        var participation = CreateParticipation();
        participation.OpenParcel(Today);

        var shouldInvite = participation.ShouldInviteOn(Today);

        shouldInvite.Should().BeFalse();
    }

    [Fact]
    public void Member_who_dismissed_the_invitation_today_is_not_invited()
    {
        var participation = CreateParticipation();
        participation.DismissInvitation(Today);

        var shouldInvite = participation.ShouldInviteOn(Today);

        shouldInvite.Should().BeFalse();
    }

    [Fact]
    public void Member_who_opened_the_parcel_and_dismissed_the_invitation_yesterday_is_invited_again()
    {
        var participation = CreateParticipation();
        participation.OpenParcel(Today.AddDays(-1));
        participation.DismissInvitation(Today.AddDays(-1));

        var shouldInvite = participation.ShouldInviteOn(Today);

        shouldInvite.Should().BeTrue();
    }
}

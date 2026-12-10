using FluentAssertions;
using Games.Domain.ThematicChallengeParticipations;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.ThematicChallengeParticipations;

public class ThematicChallengeParticipationTests
{
    private const int Bonus = 500;
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid FirstChallengeId = Guid.NewGuid();
    private static readonly Guid SecondChallengeId = Guid.NewGuid();
    private static readonly Guid[] Chain = [FirstChallengeId, SecondChallengeId];

    private static ThematicChallengeParticipation CreateParticipation() => new(WellKnownUsers.Explorer, Guid.NewGuid());

    private static ThematicChallengeParticipation CreateSolvedParticipation()
    {
        var participation = CreateParticipation();
        participation.Activate(FirstChallengeId);
        participation.RecordSolved(FirstChallengeId, Chain, Bonus, Now.AddHours(-1));
        participation.Activate(SecondChallengeId);
        participation.RecordSolved(SecondChallengeId, Chain, Bonus, Now);
        return participation;
    }

    [Fact]
    public void Another_challenge_cannot_be_activated_while_one_is_active()
    {
        var participation = CreateParticipation();
        participation.Activate(FirstChallengeId);

        var activation = () => participation.Activate(SecondChallengeId);

        activation.Should().Throw<DomainException>();
        participation.ActiveChallengeId.Should().Be(FirstChallengeId);
    }

    [Fact]
    public void Solved_challenge_cannot_be_activated_again()
    {
        var participation = CreateParticipation();
        participation.Activate(FirstChallengeId);
        participation.RecordSolved(FirstChallengeId, Chain, Bonus, Now);

        var activation = () => participation.Activate(FirstChallengeId);

        activation.Should().Throw<DomainException>();
        participation.ActiveChallengeId.Should().BeNull();
    }

    [Fact]
    public void Solving_the_last_challenge_in_the_chain_solves_the_thematic_challenge_with_its_bonus()
    {
        var participation = CreateParticipation();
        participation.Activate(SecondChallengeId);
        participation.RecordSolved(SecondChallengeId, Chain, Bonus, Now.AddHours(-1));
        participation.Activate(FirstChallengeId);

        participation.RecordSolved(FirstChallengeId, Chain, Bonus, Now);

        participation.Status.Should().Be(ThematicChallengeParticipationStatus.Solved);
        participation.SolvedAt.Should().Be(Now);
        participation.ExperienceGained.Should().Be(Bonus);
    }

    [Fact]
    public void Solving_again_after_the_thematic_challenge_is_solved_does_not_award_the_bonus_a_second_time()
    {
        var participation = CreateSolvedParticipation();

        var solving = () => participation.RecordSolved(SecondChallengeId, Chain, Bonus * 2, Now.AddHours(1));

        solving.Should().Throw<DomainException>();
        participation.SolvedAt.Should().Be(Now);
        participation.ExperienceGained.Should().Be(Bonus);
    }

    [Fact]
    public void Participation_without_an_active_challenge_cannot_deactivate()
    {
        var participation = CreateParticipation();

        var deactivation = () => participation.Deactivate();

        deactivation.Should().Throw<DomainException>();
    }

    [Fact]
    public void While_one_challenge_is_active_the_unsolved_ones_are_locked_and_the_solved_ones_stay_solved()
    {
        var thirdChallengeId = Guid.NewGuid();

        ThematicChallengeParticipation.StateOf(FirstChallengeId, SecondChallengeId, [FirstChallengeId])
            .Should().Be(ChainChallengeState.Solved);
        ThematicChallengeParticipation.StateOf(SecondChallengeId, SecondChallengeId, [FirstChallengeId])
            .Should().Be(ChainChallengeState.Active);
        ThematicChallengeParticipation.StateOf(thirdChallengeId, SecondChallengeId, [FirstChallengeId])
            .Should().Be(ChainChallengeState.Locked);
        ThematicChallengeParticipation.StateOf(thirdChallengeId, null, [FirstChallengeId])
            .Should().Be(ChainChallengeState.Available);
    }
}

using FluentAssertions;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.ThematicChallengeParticipations;

public class ThematicChallengePlayTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid ChallengeId = Guid.NewGuid();

    private static ThematicChallenge CreateDraftThematicChallenge() =>
        new("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);

    [Fact]
    public void Challenge_from_an_unpublished_thematic_challenge_cannot_be_activated()
    {
        var thematicChallenge = CreateDraftThematicChallenge();
        var participation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);

        var activation = () => new ThematicChallengePlay().Activate(thematicChallenge, participation, ChallengeId, Now);

        activation.Should().Throw<DomainException>();
        participation.ActiveChallengeId.Should().BeNull();
    }

    [Fact]
    public void Challenge_from_an_expired_thematic_challenge_cannot_be_activated()
    {
        var thematicChallenge = CreateDraftThematicChallenge();
        thematicChallenge.Publish(Now.AddDays(-ThematicChallenge.WeeklyDurationInDays));
        var participation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);

        var activation = () => new ThematicChallengePlay().Activate(thematicChallenge, participation, ChallengeId, Now);

        activation.Should().Throw<DomainException>();
        participation.ActiveChallengeId.Should().BeNull();
    }

    [Fact]
    public void Activating_the_challenge_that_is_already_active_keeps_it_active()
    {
        var thematicChallenge = CreateDraftThematicChallenge();
        thematicChallenge.Publish(Now.AddDays(-1));
        var participation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);
        participation.Activate(ChallengeId);

        new ThematicChallengePlay().Activate(thematicChallenge, participation, ChallengeId, Now);

        participation.ActiveChallengeId.Should().Be(ChallengeId);
    }
}

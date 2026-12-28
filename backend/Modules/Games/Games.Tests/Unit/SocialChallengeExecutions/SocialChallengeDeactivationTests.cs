using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.Locations;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.SocialChallengeExecutions;

public class SocialChallengeDeactivationTests
{
    private static readonly Location ChallengeLocation = new(45.2551, 19.8452);
    private static readonly DateTime Now = new(2026, 11, 24, 11, 30, 0, DateTimeKind.Utc);

    private readonly SocialChallengeDeactivation _deactivation = new();

    private static ThematicChallenge CreatePublishedThematicChallenge()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);
        thematicChallenge.Publish(Now.AddDays(-1));
        return thematicChallenge;
    }

    private static SocialChallenge CreatePublishedChainChallenge(ThematicChallenge thematicChallenge)
    {
        var challenge = new SocialChallenge("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)),
            new Gathering(2, 10), new Completion(300, "Podne je vaše!"), ChallengeLocation, new ChainMembership(ChainKind.ThematicChallenge, thematicChallenge.Id));
        challenge.PublishWithThematicChallenge();
        return challenge;
    }

    [Fact]
    public void Social_challenge_that_is_not_active_in_the_explorers_participation_cannot_be_deactivated()
    {
        var thematicChallenge = CreatePublishedThematicChallenge();
        var challenge = CreatePublishedChainChallenge(thematicChallenge);
        var participation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);

        var deactivation = () => _deactivation.Deactivate(challenge, null, participation, WellKnownUsers.Explorer, Now);

        deactivation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Social_challenge_activated_in_the_circle_but_not_started_is_deactivated_only_in_the_participation()
    {
        var thematicChallenge = CreatePublishedThematicChallenge();
        var challenge = CreatePublishedChainChallenge(thematicChallenge);
        var participation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);
        participation.Activate(challenge.Id);

        _deactivation.Deactivate(challenge, null, participation, WellKnownUsers.Explorer, Now);

        participation.ActiveChallengeId.Should().BeNull();
    }
}

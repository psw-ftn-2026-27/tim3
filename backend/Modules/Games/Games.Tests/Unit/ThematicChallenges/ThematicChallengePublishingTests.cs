using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.ThematicChallenges;

public class ThematicChallengePublishingTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Location Square = new(45.2551, 19.8452);

    private readonly ThematicChallengePublishing _publishing = new();

    private static ThematicChallenge CreateThematicChallenge(PlaceKind placeKind) =>
        new("Tematski izazov", null, new Place(placeKind, "Mesto"), 500, null);

    private static ThematicChallenge CreatePublishedThematicChallenge(PlaceKind placeKind, DateTime publishedAt)
    {
        var thematicChallenge = CreateThematicChallenge(placeKind);
        thematicChallenge.Publish(publishedAt);
        return thematicChallenge;
    }

    private static Quiz CreateReadyQuiz(Guid thematicChallengeId)
    {
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Trg slobode", "Odgovori na tri pitanja.", 30), new ChainMembership(ChainKind.ThematicChallenge, thematicChallengeId));
        quiz.AddQuestion("Prvo pitanje?", [new Answer("Da", true), new Answer("Ne", false)]);
        quiz.AddQuestion("Drugo pitanje?", [new Answer("Da", true), new Answer("Ne", false)]);
        quiz.AddQuestion("Treće pitanje?", [new Answer("Da", true), new Answer("Ne", false)]);
        quiz.UpdateDetails(new QuizDetails("Trg slobode", "Odgovori na tri pitanja.", 30), Square);
        return quiz;
    }

    private static SocialChallenge CreateSocialChallenge(Guid thematicChallengeId, Location? location) =>
        new("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)), new Gathering(3, 10),
            new Completion(100, "Bravo!"), location, new ChainMembership(ChainKind.ThematicChallenge, thematicChallengeId));

    private static LocationChallenge CreateLocationChallenge(Guid thematicChallengeId) =>
        new("Skriveni trgovi", Square, 200, [new HiddenPoint("/api/media/images/trg.jpg", new Location(45.2563, 19.8467))],
            new ChainMembership(ChainKind.ThematicChallenge, thematicChallengeId));

    [Fact]
    public void Thematic_challenge_with_fewer_than_two_challenges_in_its_chain_cannot_be_published()
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);
        var quiz = CreateReadyQuiz(thematicChallenge.Id);

        var publication = () => _publishing.Publish(thematicChallenge, [quiz], [], [], null, Now);

        publication.Should().Throw<DomainException>();
    }

    [Fact]
    public void Thematic_challenge_cannot_be_published_while_another_of_the_same_kind_is_current()
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);
        var previous = CreatePublishedThematicChallenge(PlaceKind.City, Now.AddDays(-6));

        var publication = () => _publishing.Publish(thematicChallenge, [CreateReadyQuiz(thematicChallenge.Id)], [],
            [CreateLocationChallenge(thematicChallenge.Id)], previous, Now);

        publication.Should().Throw<DomainException>();
    }

    [Fact]
    public void Current_thematic_challenge_of_the_other_kind_does_not_prevent_publication()
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);
        var previous = CreatePublishedThematicChallenge(PlaceKind.Country, Now.AddDays(-1));

        _publishing.Publish(thematicChallenge, [CreateReadyQuiz(thematicChallenge.Id)], [],
            [CreateLocationChallenge(thematicChallenge.Id)], previous, Now);

        thematicChallenge.Status.Should().Be(ThematicChallengeStatus.Published);
    }

    [Fact]
    public void Publishing_a_thematic_challenge_publishes_every_quiz_and_social_challenge_in_its_chain()
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);
        var quiz = CreateReadyQuiz(thematicChallenge.Id);
        var socialChallenge = CreateSocialChallenge(thematicChallenge.Id, Square);

        _publishing.Publish(thematicChallenge, [quiz], [socialChallenge], [CreateLocationChallenge(thematicChallenge.Id)], null, Now);

        thematicChallenge.Status.Should().Be(ThematicChallengeStatus.Published);
        quiz.Status.Should().Be(QuizStatus.Published);
        socialChallenge.Status.Should().Be(SocialChallengeStatus.Published);
    }

    [Fact]
    public void Thematic_challenge_with_a_chained_challenge_that_cannot_be_published_cannot_be_published()
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);
        var socialChallengeWithoutLocation = CreateSocialChallenge(thematicChallenge.Id, null);

        var publication = () => _publishing.Publish(thematicChallenge, [CreateReadyQuiz(thematicChallenge.Id)],
            [socialChallengeWithoutLocation], [], null, Now);

        publication.Should().Throw<DomainException>();
    }
}

using FluentAssertions;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.ThematicChallenges;

public class ThematicChallengeTests
{
    [Fact]
    public void Thematic_challenge_is_created_as_a_draft()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);

        thematicChallenge.Status.Should().Be(ThematicChallengeStatus.Draft);
    }

    [Theory]
    [InlineData("", "Novi Sad", 500)]
    [InlineData("   ", "Novi Sad", 500)]
    [InlineData("Nedelja u Novom Sadu", "", 500)]
    [InlineData("Nedelja u Novom Sadu", "   ", 500)]
    [InlineData("Nedelja u Novom Sadu", "Novi Sad", 0)]
    [InlineData("Nedelja u Novom Sadu", "Novi Sad", -10)]
    public void Thematic_challenge_requires_a_name_a_place_and_experience_greater_than_zero(string name, string placeName,
        int experienceGained)
    {
        var creation = () => new ThematicChallenge(name, null, new Place(PlaceKind.City, placeName), experienceGained, null);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(PlaceKind.City, "Novi Sad", ThematicChallengeKind.Weekly)]
    [InlineData(PlaceKind.Country, "Srbija", ThematicChallengeKind.Monthly)]
    public void Thematic_challenge_in_a_city_is_weekly_and_in_a_country_monthly(PlaceKind placeKind, string placeName,
        ThematicChallengeKind expectedKind)
    {
        var thematicChallenge = new ThematicChallenge("Tematski izazov", null, new Place(placeKind, placeName), 500, null);

        thematicChallenge.Kind.Should().Be(expectedKind);
    }
}

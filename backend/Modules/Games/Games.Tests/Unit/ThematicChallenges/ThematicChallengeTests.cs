using System.Globalization;
using FluentAssertions;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.ThematicChallenges;

public class ThematicChallengeTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

    private static ThematicChallenge CreateThematicChallenge(PlaceKind placeKind) =>
        new("Tematski izazov", null, new Place(placeKind, "Mesto"), 500, null);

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

    [Fact]
    public void Published_thematic_challenge_is_published_on_the_publication_date()
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);

        thematicChallenge.Publish(Now);

        thematicChallenge.Status.Should().Be(ThematicChallengeStatus.Published);
        thematicChallenge.PublishedAt.Should().Be(Now);
    }

    [Fact]
    public void Thematic_challenge_that_is_not_a_draft_cannot_be_published()
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);
        thematicChallenge.Publish(Now);

        var publication = () => thematicChallenge.Publish(Now.AddDays(10));

        publication.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(PlaceKind.City, "2026-12-08T12:00:00", "2026-12-15T12:00:00")]
    [InlineData(PlaceKind.Country, "2026-12-08T12:00:00", "2027-01-08T12:00:00")]
    [InlineData(PlaceKind.Country, "2027-01-31T12:00:00", "2027-02-28T12:00:00")]
    public void Weekly_deadline_is_seven_days_and_monthly_the_same_day_of_the_next_month(PlaceKind placeKind,
        string publishedAt, string expectedDeadline)
    {
        var thematicChallenge = CreateThematicChallenge(placeKind);
        thematicChallenge.Publish(DateTime.Parse(publishedAt, CultureInfo.InvariantCulture));

        var deadline = thematicChallenge.Deadline();

        deadline.Should().Be(DateTime.Parse(expectedDeadline, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void Thematic_challenge_expires_only_when_its_deadline_is_reached(int secondsFromDeadline, bool expectedExpired)
    {
        var thematicChallenge = CreateThematicChallenge(PlaceKind.City);
        thematicChallenge.Publish(Now);

        var expired = thematicChallenge.IsExpiredAt(Now.AddDays(7).AddSeconds(secondsFromDeadline));

        expired.Should().Be(expectedExpired);
    }
}

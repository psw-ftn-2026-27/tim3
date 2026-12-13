using FluentAssertions;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.SocialChallenges;

public class GatheringTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void Gathering_requires_at_least_two_people(int peopleRequired)
    {
        var creation = () => new Gathering(peopleRequired, 10);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(50.1)]
    public void Gathering_radius_is_greater_than_zero_and_at_most_fifty_meters(double radius)
    {
        var creation = () => new Gathering(2, radius);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(71, 15)]
    [InlineData(2, 2.5)]
    public void Gathering_of_more_people_than_fit_in_the_circle_is_rejected(int peopleRequired, double radius)
    {
        var creation = () => new Gathering(peopleRequired, radius);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(70, 15)]
    [InlineData(2, 2.6)]
    public void Gathering_of_as_many_people_as_fit_in_the_circle_is_accepted(int peopleRequired, double radius)
    {
        var gathering = new Gathering(peopleRequired, radius);

        gathering.PeopleRequired.Should().Be(peopleRequired);
        gathering.Radius.Should().Be(radius);
    }
}

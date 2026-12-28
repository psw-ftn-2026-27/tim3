using FluentAssertions;
using Games.Domain.Competitions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Competitions;

public class ParticipantLimitsTests
{
    [Theory]
    [InlineData(1, null)]
    [InlineData(10, 1)]
    public void Limits_below_two_participants_or_two_team_members_are_rejected(int maxParticipants, int? maxTeamSize)
    {
        var creation = () => new ParticipantLimits(maxParticipants, maxTeamSize);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Two_teams_of_two_members_are_the_smallest_limits()
    {
        var creation = () => new ParticipantLimits(2, 2);

        creation.Should().NotThrow();
    }
}

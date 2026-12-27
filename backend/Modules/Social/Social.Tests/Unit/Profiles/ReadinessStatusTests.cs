using FluentAssertions;
using Shared.Domain.Exceptions;
using Social.Domain.Profiles;
using Xunit;

namespace Social.Tests.Unit.Profiles;

public class ReadinessStatusTests
{
    [Fact]
    public void Readiness_status_longer_than_the_limit_is_rejected()
    {
        var tooLong = new string('a', ReadinessStatus.MaxLength + 1);

        var creating = () => new ReadinessStatus(tooLong, ProfileVisibility.Everyone);

        creating.Should().Throw<DomainException>();
    }

    [Fact]
    public void Empty_readiness_status_is_accepted()
    {
        var status = new ReadinessStatus(string.Empty, ProfileVisibility.FollowersOnly);

        status.Text.Should().BeEmpty();
    }
}

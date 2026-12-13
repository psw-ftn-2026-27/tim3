using FluentAssertions;
using Games.Domain.ExplorerExperiences;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.ExplorerExperiences;

public class ExplorerExperienceTests
{
    [Fact]
    public void Total_experience_does_not_accept_a_negative_amount()
    {
        var explorerExperience = new ExplorerExperience(WellKnownUsers.Explorer, 100);

        var adding = () => explorerExperience.AddExperience(-1);

        adding.Should().Throw<DomainException>();
        explorerExperience.TotalExperience.Should().Be(100);
    }

    [Fact]
    public void Total_experience_accepts_a_reward_of_zero()
    {
        var explorerExperience = new ExplorerExperience(WellKnownUsers.Explorer, 100);

        explorerExperience.AddExperience(0);

        explorerExperience.TotalExperience.Should().Be(100);
    }
}

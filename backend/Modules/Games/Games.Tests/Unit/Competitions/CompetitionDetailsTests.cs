using FluentAssertions;
using Games.Domain.Competitions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Competitions;

public class CompetitionDetailsTests
{
    [Theory]
    [InlineData("   ", "Ko će pre do cilja?", 500)]
    [InlineData("Trka kroz grad", "   ", 500)]
    [InlineData("Trka kroz grad", "Ko će pre do cilja?", 0)]
    public void Details_with_missing_text_or_without_experience_are_rejected(string name, string description, int experienceGained)
    {
        var creation = () => new CompetitionDetails(name, description, experienceGained);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Name_can_fill_its_limit_and_one_point_of_experience_is_enough()
    {
        var creation = () => new CompetitionDetails(new string('a', 200), "Ko će pre do cilja?", 1);

        creation.Should().NotThrow();
    }

    [Fact]
    public void Name_longer_than_its_limit_is_rejected()
    {
        var creation = () => new CompetitionDetails(new string('a', 201), "Ko će pre do cilja?", 500);

        creation.Should().Throw<DomainException>();
    }
}

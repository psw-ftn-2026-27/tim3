using FluentAssertions;
using Games.Domain.ExplorerExperiences;
using Xunit;

namespace Games.Tests.Unit.ExplorerExperiences;

public class TitleTests
{
    [Theory]
    [InlineData(499, "Rookie")]
    [InlineData(500, "Wanderer")]
    public void Explorer_has_the_highest_title_whose_required_experience_is_reached(int totalExperience, string expectedTitle)
    {
        var title = Title.For(totalExperience);

        title.Name.Should().Be(expectedTitle);
    }

    [Fact]
    public void There_is_no_title_after_legend()
    {
        var legend = Title.For(20000);

        var nextTitle = Title.NextAfter(legend);

        nextTitle.Should().BeNull();
    }
}

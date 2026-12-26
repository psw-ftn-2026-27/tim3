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

    [Theory]
    [InlineData(499, new[] { "Rookie" })]
    [InlineData(500, new[] { "Rookie", "Wanderer" })]
    public void Explorer_has_earned_every_title_whose_required_experience_is_reached(int totalExperience, string[] expectedTitles)
    {
        var titles = Title.EarnedWith(totalExperience);

        titles.Select(title => title.Name).Should().Equal(expectedTitles);
    }

    [Fact]
    public void There_is_no_title_after_legend()
    {
        var legend = Title.For(20000);

        var nextTitle = Title.NextAfter(legend);

        nextTitle.Should().BeNull();
    }
}

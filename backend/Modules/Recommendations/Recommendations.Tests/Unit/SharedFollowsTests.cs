using FluentAssertions;
using Recommendations.Core.UserGraph;
using Xunit;

namespace Recommendations.Tests.Unit;

public class SharedFollowsTests
{
    [Theory]
    [InlineData(1, 5)]
    [InlineData(3, 3)]
    public void Number_that_would_reveal_who_follows_the_person_is_hidden(int count, int followedByUserCount)
    {
        var sharedFollows = new SharedFollows(count, followedByUserCount);

        sharedFollows.VisibleCount.Should().BeNull();
    }

    [Theory]
    [InlineData(2, 3)]
    [InlineData(4, 5)]
    public void Number_that_reveals_nobody_is_visible(int count, int followedByUserCount)
    {
        var sharedFollows = new SharedFollows(count, followedByUserCount);

        sharedFollows.VisibleCount.Should().Be(count);
    }
}

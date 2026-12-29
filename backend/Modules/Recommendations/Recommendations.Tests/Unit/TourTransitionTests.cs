using FluentAssertions;
using Recommendations.Core.UserGraph;
using Xunit;

namespace Recommendations.Tests.Unit;

public class TourTransitionTests
{
    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void Transition_is_frequent_only_when_at_least_three_users_made_it(int userCount, bool expected)
    {
        var transition = new TourTransition(Guid.NewGuid(), Guid.NewGuid(), userCount);

        transition.IsFrequent.Should().Be(expected);
    }
}

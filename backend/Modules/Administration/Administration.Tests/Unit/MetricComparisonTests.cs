using Administration.Core.Analytics;
using FluentAssertions;
using Xunit;

namespace Administration.Tests.Unit;

public class MetricComparisonTests
{
    [Theory]
    [InlineData(150, 120, 25)]
    [InlineData(90, 120, -25)]
    [InlineData(120, 120, 0)]
    public void Growth_and_decline_are_a_percentage_of_the_previous_value(int current, int previous, double expected)
    {
        var comparison = new MetricComparison(current, previous);

        comparison.ChangePercent.Should().Be(expected);
    }

    [Fact]
    public void Comparison_is_not_possible_when_the_previous_value_is_zero()
    {
        var comparison = new MetricComparison(10, 0);

        comparison.ChangePercent.Should().BeNull();
    }
}

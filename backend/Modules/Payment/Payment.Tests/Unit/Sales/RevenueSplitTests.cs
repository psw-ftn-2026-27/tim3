using FluentAssertions;
using Payment.Domain.Sales;
using Xunit;

namespace Payment.Tests.Unit.Sales;

public sealed class RevenueSplitTests
{
    [Theory]
    [InlineData(100, 85, 15)]
    [InlineData(99, 84, 15)]
    [InlineData(1, 0, 1)]
    public void The_author_gets_85_percent_rounded_down_and_the_platform_the_rest(int paid, int author, int platform)
    {
        var split = new RevenueSplit(paid);

        split.AuthorShareInEc.Should().Be(author);
        split.PlatformShareInEc.Should().Be(platform);
    }
}

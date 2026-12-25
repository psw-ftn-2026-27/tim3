using Administration.Core.Analytics;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Administration.Tests.Unit;

public class PeriodTests
{
    private static readonly DateOnly Today = new(2026, 3, 31);

    [Fact]
    public void Period_that_starts_after_it_ends_is_rejected()
    {
        var create = () => new Period(Today, Today.AddDays(-1), Today);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_that_ends_in_the_future_is_rejected()
    {
        var create = () => new Period(Today, Today.AddDays(1), Today);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Previous_period_has_as_many_days_and_ends_the_day_before_the_period_starts()
    {
        var period = LastDays(10);

        var previous = period.GetPrevious();

        previous.From.Should().Be(new DateOnly(2026, 3, 12));
        previous.To.Should().Be(new DateOnly(2026, 3, 21));
    }

    [Fact]
    public void Period_of_31_days_is_divided_into_days()
    {
        var period = LastDays(31);

        var parts = period.GetParts();

        parts.Should().HaveCount(31);
        parts.Should().OnlyContain(part => part.From == part.To);
        parts.First().From.Should().Be(period.From);
        parts.Last().To.Should().Be(period.To);
    }

    [Fact]
    public void Period_longer_than_31_days_is_divided_into_weeks_and_the_last_one_may_be_shorter()
    {
        var period = LastDays(32);

        var parts = period.GetParts();

        parts.Select(part => (part.From, part.To)).Should().Equal(
            (new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 6)),
            (new DateOnly(2026, 3, 7), new DateOnly(2026, 3, 13)),
            (new DateOnly(2026, 3, 14), new DateOnly(2026, 3, 20)),
            (new DateOnly(2026, 3, 21), new DateOnly(2026, 3, 27)),
            (new DateOnly(2026, 3, 28), new DateOnly(2026, 3, 31)));
    }

    // Ends today, the latest day a period may end on.
    private static Period LastDays(int count)
    {
        return new Period(Today.AddDays(1 - count), Today, Today);
    }
}

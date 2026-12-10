using FluentAssertions;
using Payment.Domain.Trials;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Trials;

public class TrialTests
{
    private static readonly DateTime StartedAt = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    public void Trial_is_active_until_just_before_seven_days_after_it_started(long ticksFromExpiry, bool active)
    {
        var trial = new Trial(WellKnownUsers.Explorer, Guid.NewGuid(), 2, StartedAt);

        var isActive = trial.IsActiveAt(StartedAt.AddDays(7).AddTicks(ticksFromExpiry));

        isActive.Should().Be(active);
    }
}

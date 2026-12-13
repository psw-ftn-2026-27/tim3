using FluentAssertions;
using Payment.Domain.Trials;
using Shared.Domain.Exceptions;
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
        var trial = CreateTrial();

        var isActive = trial.IsActiveAt(StartedAt.AddDays(7).AddTicks(ticksFromExpiry));

        isActive.Should().Be(active);
    }

    [Theory]
    [InlineData(-1, TrialPhase.Active)]
    [InlineData(0, TrialPhase.Expired)]
    public void Trial_that_was_not_bought_is_active_before_expiry_and_expired_from_it(long ticksFromExpiry, TrialPhase expected)
    {
        var trial = CreateTrial();

        var status = trial.StatusAt(trial.ExpiresAt.AddTicks(ticksFromExpiry));

        status.Should().Be(expected);
    }

    [Fact]
    public void Trial_stays_converted_after_the_purchase_also_past_its_expiry()
    {
        var trial = CreateTrial();
        trial.Convert(StartedAt.AddDays(1));

        var status = trial.StatusAt(trial.ExpiresAt.AddDays(1));

        status.Should().Be(TrialPhase.Converted);
    }

    [Fact]
    public void Converted_trial_is_no_longer_active_even_before_expiry()
    {
        var trial = CreateTrial();
        trial.Convert(StartedAt.AddDays(1));

        var isActive = trial.IsActiveAt(StartedAt.AddDays(2));

        isActive.Should().BeFalse();
    }

    [Fact]
    public void Converted_trial_cannot_be_converted_again()
    {
        var trial = CreateTrial();
        var firstPurchase = StartedAt.AddDays(1);
        trial.Convert(firstPurchase);

        var conversion = () => trial.Convert(StartedAt.AddDays(2));

        conversion.Should().Throw<DomainException>();
        trial.ConvertedAt.Should().Be(firstPurchase);
    }

    [Fact]
    public void Expired_trial_cannot_be_converted()
    {
        var trial = CreateTrial();

        var conversion = () => trial.Convert(trial.ExpiresAt);

        conversion.Should().Throw<DomainException>();
        trial.ConvertedAt.Should().BeNull();
    }

    private static Trial CreateTrial()
    {
        return new Trial(WellKnownUsers.Explorer, Guid.NewGuid(), 2, StartedAt);
    }
}

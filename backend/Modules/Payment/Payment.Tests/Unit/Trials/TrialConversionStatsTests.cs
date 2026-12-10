using FluentAssertions;
using Payment.Domain.Trials;
using Xunit;

namespace Payment.Tests.Unit.Trials;

public class TrialConversionStatsTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Conversion_rate_is_converted_trials_over_converted_and_expired_ones_leaving_out_active_ones()
    {
        Trial[] trials = [Converted(TimeSpan.FromHours(24)), Expired(), Expired(), Expired(), Active(), Active()];

        var conversion = new TrialConversionStats().Calculate(trials, Now);

        conversion.Should().BeEquivalentTo(new { Started = 6, Converted = 1, Expired = 3, Active = 2, ConversionRate = 0.25 });
    }

    [Fact]
    public void Without_ended_trials_there_is_no_conversion_rate_rather_than_zero()
    {
        Trial[] trials = [Active(), Active()];

        var conversion = new TrialConversionStats().Calculate(trials, Now);

        conversion.ConversionRate.Should().BeNull();
    }

    [Fact]
    public void Average_time_to_purchase_is_taken_only_over_converted_trials()
    {
        Trial[] trials = [Converted(TimeSpan.FromHours(24)), Converted(TimeSpan.FromHours(48)), Expired(), Active()];

        var conversion = new TrialConversionStats().Calculate(trials, Now);

        conversion.AverageTimeToPurchase.Should().Be(TimeSpan.FromHours(36));
    }

    [Fact]
    public void Without_converted_trials_there_is_no_average_time_to_purchase()
    {
        Trial[] trials = [Expired(), Active()];

        var conversion = new TrialConversionStats().Calculate(trials, Now);

        conversion.AverageTimeToPurchase.Should().BeNull();
    }

    private static Trial Active()
    {
        return new Trial(Guid.NewGuid(), Guid.NewGuid(), 1, Now.AddDays(-1));
    }

    private static Trial Expired()
    {
        return new Trial(Guid.NewGuid(), Guid.NewGuid(), 1, Now.AddDays(-Trial.DurationInDays - 1));
    }

    private static Trial Converted(TimeSpan timeToPurchase)
    {
        var startedAt = Now.AddDays(-3);
        var trial = new Trial(Guid.NewGuid(), Guid.NewGuid(), 1, startedAt);
        trial.Convert(startedAt.Add(timeToPurchase));
        return trial;
    }
}

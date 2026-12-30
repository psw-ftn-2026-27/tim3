using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class HourWeatherTests
{
    private static readonly DateTimeOffset Time = new(2026, 7, 1, 9, 0, 0, TimeSpan.FromHours(2));

    [Theory]
    [InlineData(20, 0, 10, WeatherState.Thunderstorm, HourQuality.Dangerous)]
    [InlineData(20, 0, 10, WeatherState.FreezingRain, HourQuality.Dangerous)]
    [InlineData(20, 4, 10, WeatherState.Rain, HourQuality.Bad)]
    [InlineData(20, 3.9, 10, WeatherState.Rain, HourQuality.Difficult)]
    [InlineData(20, 0.5, 10, WeatherState.Rain, HourQuality.Difficult)]
    [InlineData(20, 0.4, 10, WeatherState.Rain, HourQuality.Good)]
    [InlineData(20, 0, 50, WeatherState.Clear, HourQuality.Bad)]
    [InlineData(20, 0, 49.9, WeatherState.Clear, HourQuality.Difficult)]
    [InlineData(20, 0, 30, WeatherState.Clear, HourQuality.Difficult)]
    [InlineData(20, 0, 29.9, WeatherState.Clear, HourQuality.Good)]
    [InlineData(35, 0, 10, WeatherState.Clear, HourQuality.Bad)]
    [InlineData(34.9, 0, 10, WeatherState.Clear, HourQuality.Difficult)]
    [InlineData(30, 0, 10, WeatherState.Clear, HourQuality.Difficult)]
    [InlineData(29.9, 0, 10, WeatherState.Clear, HourQuality.Good)]
    [InlineData(-5, 0, 10, WeatherState.Clear, HourQuality.Bad)]
    [InlineData(-4.9, 0, 10, WeatherState.Clear, HourQuality.Difficult)]
    [InlineData(5, 0, 10, WeatherState.Clear, HourQuality.Difficult)]
    [InlineData(5.1, 0, 10, WeatherState.Clear, HourQuality.Good)]
    [InlineData(20, 0, 10, WeatherState.Fog, HourQuality.Difficult)]
    [InlineData(20, 0, 10, WeatherState.Snow, HourQuality.Difficult)]
    [InlineData(20, 0, 10, WeatherState.Unknown, HourQuality.Difficult)]
    [InlineData(20, 0, 10, WeatherState.Overcast, HourQuality.Good)]
    public void Hour_is_as_good_as_its_worst_weather_allows(
        double temperature, double precipitation, double wind, WeatherState state, HourQuality expected)
    {
        var hour = new HourWeather(Time, temperature, precipitation, wind, state);

        hour.Quality.Should().Be(expected);
    }

    [Fact]
    public void Hour_with_heavy_precipitation_and_fog_has_the_more_severe_precipitation_reason_and_the_fog_reason()
    {
        var hour = new HourWeather(Time, 20, 6, 10, WeatherState.Fog);

        var reasons = hour.Reasons();

        reasons.Should().BeEquivalentTo([AssessmentReasonKind.HeavyPrecipitation, AssessmentReasonKind.Fog]);
    }
}

using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class VisitSlotTests
{
    // The forecast starts at 8 by the local time of the tour's place, which is 6 in UTC.
    private static readonly DateTimeOffset ForecastStart = new(2026, 7, 1, 8, 0, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset Now = new(2026, 7, 1, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateTime NineOClock = new(2026, 7, 1, 9, 0, 0);

    // One hour per letter, starting at 9: good, difficult (wind), bad (heavy rain), dangerous (storm).
    private static List<HourWeather> CreateHoursFromNine(string qualities) =>
        qualities.Select((quality, index) =>
        {
            var time = ForecastStart.AddHours(index + 1);
            return quality switch
            {
                'G' => new HourWeather(time, 20, 0, 10, WeatherState.Clear),
                'D' => new HourWeather(time, 20, 0, 35, WeatherState.Clear),
                'B' => new HourWeather(time, 20, 5, 10, WeatherState.Rain),
                _ => new HourWeather(time, 20, 0, 10, WeatherState.Thunderstorm)
            };
        }).ToList();

    private static List<HourWeather> CreateGoodForecast(int hours) =>
        Enumerable.Range(0, hours)
            .Select(index => new HourWeather(ForecastStart.AddHours(index), 20, 0, 10, WeatherState.Clear))
            .ToList();

    // Good hours from half a day before the offset changes to half a day after it.
    private static List<HourWeather> CreateForecastAcrossOffsetChange(DateTimeOffset change, int offsetBefore, int offsetAfter) =>
        Enumerable.Range(-12, 24)
            .Select(index => change.AddHours(index).ToOffset(TimeSpan.FromHours(index < 0 ? offsetBefore : offsetAfter)))
            .Select(time => new HourWeather(time, 20, 0, 10, WeatherState.Clear))
            .ToList();

    [Theory]
    [InlineData("GGG", SlotRating.Favourable)]
    [InlineData("GDG", SlotRating.ConditionallyFavourable)]
    [InlineData("GBGG", SlotRating.ConditionallyFavourable)]
    [InlineData("GBG", SlotRating.ConditionallyFavourable)]
    [InlineData("GB", SlotRating.Unfavourable)]
    [InlineData("GGGS", SlotRating.Unfavourable)]
    public void Slot_is_rated_by_its_hours(string qualities, SlotRating expected)
    {
        var slot = new VisitSlot(NineOClock, qualities.Length * 60);

        var result = slot.Assess(CreateHoursFromNine(qualities), Now);

        result.Assessment!.Rating.Should().Be(expected);
    }

    [Fact]
    public void Consecutive_hours_with_the_same_reason_make_one_period_and_separated_ones_make_their_own()
    {
        var slot = new VisitSlot(NineOClock, 300);

        var result = slot.Assess(CreateHoursFromNine("BBGBG"), Now);

        var nine = ForecastStart.AddHours(1);
        result.Assessment!.Reasons().Should().Equal(
            new AssessmentReason(AssessmentReasonKind.HeavyPrecipitation, new WeatherPeriod(nine, nine.AddHours(2))),
            new AssessmentReason(AssessmentReasonKind.HeavyPrecipitation, new WeatherPeriod(nine.AddHours(3), nine.AddHours(4))));
    }

    [Fact]
    public void Slot_is_summarised_by_its_extreme_temperatures_total_precipitation_and_strongest_wind()
    {
        var slot = new VisitSlot(NineOClock, 180);
        var nine = ForecastStart.AddHours(1);
        List<HourWeather> forecast =
        [
            new(nine, 18, 0.5, 12, WeatherState.Rain),
            new(nine.AddHours(1), 16, 1.25, 41, WeatherState.Rain),
            new(nine.AddHours(2), 23, 0, 20, WeatherState.Clear)
        ];

        var result = slot.Assess(forecast, Now);

        result.Assessment!.LowestTemperatureCelsius.Should().Be(16);
        result.Assessment.HighestTemperatureCelsius.Should().Be(23);
        result.Assessment.TotalPrecipitationMillimetres.Should().Be(1.75);
        result.Assessment.StrongestWindKilometresPerHour.Should().Be(41);
    }

    [Fact]
    public void Ninety_minutes_from_nine_take_the_hours_of_nine_and_ten_by_the_local_time_of_the_place()
    {
        var slot = new VisitSlot(NineOClock, 90);

        var result = slot.Assess(CreateGoodForecast(24), Now);

        result.Assessment!.Hours.Select(hour => hour.Time.DateTime).Should().Equal(NineOClock, NineOClock.AddHours(1));
    }

    [Theory]
    [InlineData(0, 60, AssessmentStatus.DeparturePassed)]
    [InlineData(1, 60, AssessmentStatus.Assessed)]
    [InlineData(23, 60, AssessmentStatus.Assessed)]
    [InlineData(23, 61, AssessmentStatus.PartlyCovered)]
    [InlineData(24, 60, AssessmentStatus.NotYetAvailable)]
    public void Slot_is_assessed_only_when_it_is_ahead_and_the_forecast_covers_all_of_it(
        int hoursAfterForecastStart, int minutes, AssessmentStatus expected)
    {
        var slot = new VisitSlot(ForecastStart.DateTime.AddHours(hoursAfterForecastStart), minutes);

        var result = slot.Assess(CreateGoodForecast(24), Now);

        result.Status.Should().Be(expected);
    }

    // Summer time starts on 29 March at 1 in UTC. With the offset from before the change, the slot
    // would take the hour that starts at 10.
    [Fact]
    public void Slot_after_the_start_of_summer_time_takes_its_hour_by_the_new_offset()
    {
        var slot = new VisitSlot(new DateTime(2026, 3, 29, 9, 0, 0), 60);
        var forecast = CreateForecastAcrossOffsetChange(
            new DateTimeOffset(2026, 3, 29, 1, 0, 0, TimeSpan.Zero), offsetBefore: 1, offsetAfter: 2);

        var result = slot.Assess(forecast, forecast[0].Time);

        result.Assessment!.Hours.Should().ContainSingle()
            .Which.Time.Should().Be(new DateTimeOffset(2026, 3, 29, 9, 0, 0, TimeSpan.FromHours(2)));
    }

    // Summer time ends on 25 October at 1 in UTC, so the hour from 2 to 3 comes twice.
    [Fact]
    public void Slot_in_the_hour_that_repeats_when_summer_time_ends_takes_the_second_one()
    {
        var slot = new VisitSlot(new DateTime(2026, 10, 25, 2, 0, 0), 60);
        var forecast = CreateForecastAcrossOffsetChange(
            new DateTimeOffset(2026, 10, 25, 1, 0, 0, TimeSpan.Zero), offsetBefore: 2, offsetAfter: 1);

        var result = slot.Assess(forecast, forecast[0].Time);

        result.Assessment!.Hours.Should().ContainSingle()
            .Which.Time.Should().Be(new DateTimeOffset(2026, 10, 25, 2, 0, 0, TimeSpan.FromHours(1)));
    }

    [Theory]
    [InlineData(30, 0)]
    [InlineData(0, 1)]
    public void Departure_must_be_on_the_full_hour(int minutes, int seconds)
    {
        var creation = () => new VisitSlot(NineOClock.AddMinutes(minutes).AddSeconds(seconds), 60);

        creation.Should().Throw<DomainException>();
    }
}

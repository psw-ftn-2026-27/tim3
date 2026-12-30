using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// How suitable a slot is, derived only from its consecutive hours, so a rating cannot be set from
// outside.
public sealed record SlotAssessment
{
    public IReadOnlyList<HourWeather> Hours { get; }

    public SlotAssessment(List<HourWeather> hours)
    {
        if (hours.Count == 0)
        {
            throw new DomainException("An assessment requires at least one hour.");
        }

        Hours = hours;
    }

    public int BadHours => Hours.Count(hour => hour.Quality == HourQuality.Bad);
    public int DifficultHours => Hours.Count(hour => hour.Quality == HourQuality.Difficult);
    public double LowestTemperatureCelsius => Hours.Min(hour => hour.TemperatureCelsius);
    public double HighestTemperatureCelsius => Hours.Max(hour => hour.TemperatureCelsius);
    public double TotalPrecipitationMillimetres => Hours.Sum(hour => hour.PrecipitationMillimetres);
    public double StrongestWindKilometresPerHour => Hours.Max(hour => hour.WindSpeedKilometresPerHour);

    // One dangerous hour, or more than a third of bad ones, makes the slot unfavourable.
    public SlotRating Rating
    {
        get
        {
            if (Hours.Any(hour => hour.Quality == HourQuality.Dangerous) || BadHours * 3 > Hours.Count)
            {
                return SlotRating.Unfavourable;
            }
            return BadHours + DifficultHours > 0 ? SlotRating.ConditionallyFavourable : SlotRating.Favourable;
        }
    }

    // The most severe kind first, each kind's periods in the order of time.
    public List<AssessmentReason> Reasons()
    {
        return Hours
            .SelectMany(hour => hour.Reasons())
            .Distinct()
            .Order()
            .SelectMany(kind => PeriodsWhere(hour => hour.Reasons().Contains(kind))
                .Select(period => new AssessmentReason(kind, period)))
            .ToList();
    }

    // Consecutive hours that meet the condition make one period. The hour right after them does not meet
    // it, so the search for the next period goes on behind it.
    public List<WeatherPeriod> PeriodsWhere(Func<HourWeather, bool> condition)
    {
        var periods = new List<WeatherPeriod>();
        var index = 0;
        while (index < Hours.Count)
        {
            var length = Hours.Skip(index).TakeWhile(condition).Count();
            if (length > 0)
            {
                periods.Add(new WeatherPeriod(Hours[index].Time, EndOfHour(index + length - 1)));
            }
            index += length + 1;
        }
        return periods;
    }

    // The start of the next hour, with the offset that holds then; the last hour has no next one.
    private DateTimeOffset EndOfHour(int index)
    {
        return index + 1 < Hours.Count ? Hours[index + 1].Time : Hours[index].Time.AddHours(1);
    }
}

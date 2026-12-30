using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// When a tourist would take a tour: a departure on the full hour, in the local time of the tour's
// place and without an offset, and the duration the author entered.
public sealed record VisitSlot
{
    public DateTime Departure { get; }
    public int DurationMinutes { get; }

    public VisitSlot(DateTime departure, int durationMinutes)
    {
        if (departure.Kind != DateTimeKind.Unspecified)
        {
            throw new DomainException("A departure is in the local time of the tour's place, without an offset.");
        }
        if (departure.Ticks % TimeSpan.TicksPerHour != 0)
        {
            throw new DomainException("A departure must be on the full hour.");
        }
        if (durationMinutes <= 0)
        {
            throw new DomainException("A visit requires a positive duration.");
        }

        Departure = departure;
        DurationMinutes = durationMinutes;
    }

    // The last hour counts as a whole one.
    public int HourCount => (DurationMinutes - 1) / 60 + 1;

    // The forecast hours are consecutive, the earliest first. Only a slot that is still ahead and
    // wholly covered by them is assessed.
    public AssessmentResult Assess(List<HourWeather> forecast, DateTimeOffset now)
    {
        var offset = OffsetAtDeparture(forecast);
        if (Departure <= now.ToOffset(offset).DateTime)
        {
            return AssessmentResult.DeparturePassed();
        }
        if (Departure > forecast[^1].Time.DateTime)
        {
            return AssessmentResult.NotYetAvailable();
        }

        var start = new DateTimeOffset(Departure, offset);
        var end = start.AddHours(HourCount);
        var hours = forecast.Where(hour => hour.Time >= start && hour.Time < end).ToList();
        return hours.Count < HourCount
            ? AssessmentResult.PartlyCovered()
            : AssessmentResult.Assessed(new SlotAssessment(hours));
    }

    // The offset can change within the forecast, so it comes from the last hour not after the
    // departure by local time. A departure before the forecast takes the offset of its first hour.
    // The hour that repeats when summer time ends is read as the second one.
    private TimeSpan OffsetAtDeparture(List<HourWeather> forecast)
    {
        var hour = forecast.LastOrDefault(hour => hour.Time.DateTime <= Departure) ?? forecast[0];
        return hour.Time.Offset;
    }
}

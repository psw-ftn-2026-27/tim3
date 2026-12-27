using Shared.Domain.Exceptions;

namespace Administration.Core.Analytics;

public sealed record Period
{
    private const int LongestPeriodShownByDay = 31;
    private const int DaysInWeek = 7;

    // Both dates are included.
    public DateOnly From { get; }
    public DateOnly To { get; }

    private int DayCount => To.DayNumber - From.DayNumber + 1;

    public Period(DateOnly from, DateOnly to, DateOnly today) : this(from, to)
    {
        if (from > to)
        {
            throw new DomainException("A period must not start after it ends.");
        }
        if (to > today)
        {
            throw new DomainException("A period must not end in the future.");
        }
        // A date left out of the request arrives as the first day of the calendar, so it ends here too.
        if (from.DayNumber < DayCount)
        {
            throw new DomainException("A period must start late enough to have a previous period.");
        }
    }

    // The previous period and the parts follow from a valid period, so they are not checked again.
    private Period(DateOnly from, DateOnly to)
    {
        From = from;
        To = to;
    }

    public bool Contains(DateOnly date)
    {
        return date >= From && date <= To;
    }

    public Period GetPrevious()
    {
        return new Period(From.AddDays(-DayCount), From.AddDays(-1));
    }

    // Days for a period of up to 31 days, otherwise weeks counted from its start. The last week
    // may be shorter.
    public List<Period> GetParts()
    {
        var daysInPart = DayCount <= LongestPeriodShownByDay ? 1 : DaysInWeek;

        var parts = new List<Period>();
        for (var start = From; start <= To; start = start.AddDays(daysInPart))
        {
            var end = start.AddDays(daysInPart - 1);
            parts.Add(new Period(start, end < To ? end : To));
        }

        return parts;
    }
}

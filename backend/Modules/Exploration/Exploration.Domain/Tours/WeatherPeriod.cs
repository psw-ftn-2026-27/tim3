using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// The uninterrupted hours in which one weather condition holds, in the local time of the tour's place.
public sealed record WeatherPeriod
{
    public DateTimeOffset From { get; }
    public DateTimeOffset To { get; }

    public WeatherPeriod(DateTimeOffset from, DateTimeOffset to)
    {
        if (to <= from)
        {
            throw new DomainException("A weather period must end after it starts.");
        }

        From = from;
        To = to;
    }
}

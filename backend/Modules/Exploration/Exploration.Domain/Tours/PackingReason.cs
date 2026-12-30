namespace Exploration.Domain.Tours;

// Why an item is worth bringing. Built only through the methods below, so a period is present exactly
// when the reason is the weather.
public sealed record PackingReason
{
    public PackingReasonKind Kind { get; }
    public WeatherPeriod? Period { get; }

    private PackingReason(PackingReasonKind kind, WeatherPeriod? period)
    {
        Kind = kind;
        Period = period;
    }

    public static PackingReason FromWeather(PackingReasonKind kind, WeatherPeriod period)
    {
        return new PackingReason(kind, period);
    }

    public static PackingReason FromTour(PackingReasonKind kind)
    {
        return new PackingReason(kind, null);
    }
}

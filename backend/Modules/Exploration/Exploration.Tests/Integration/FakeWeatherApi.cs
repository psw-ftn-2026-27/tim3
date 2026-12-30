using Weather.Contracts;

namespace Exploration.Tests.Integration;

// Stands in for Weather at the contract boundary, so Exploration's tests never ask the real forecast
// service and control the weather. Remembers the coordinates it was asked for.
public sealed class FakeWeatherApi : IWeatherApi
{
    public const string Source = "Open-Meteo.com";
    public static readonly DateTimeOffset RetrievedAt = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private ForecastLookup _lookup = ForecastLookup.Unavailable();

    public (double Latitude, double Longitude)? LastAsked { get; private set; }

    public void Forecasts(List<HourlyForecast> hours)
    {
        _lookup = ForecastLookup.Available(new Forecast(Source, RetrievedAt, hours));
    }

    public void IsUnavailable()
    {
        _lookup = ForecastLookup.Unavailable();
    }

    public Task<ForecastLookup> FindForecastAsync(double latitude, double longitude)
    {
        LastAsked = (latitude, longitude);
        return Task.FromResult(_lookup);
    }
}

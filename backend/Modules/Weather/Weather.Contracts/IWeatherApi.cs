namespace Weather.Contracts;

// The only part of Weather other modules may see. A forecast appears here only as hourly values
// in Weather's own terms, never as the service that made it, so the service can change freely.
public interface IWeatherApi
{
    Task<ForecastLookup> FindForecastAsync(double latitude, double longitude);
}

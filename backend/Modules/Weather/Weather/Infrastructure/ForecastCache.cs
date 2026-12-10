using Shared.Infrastructure.Caching;
using Weather.Contracts;
using Weather.Core;

namespace Weather.Infrastructure;

internal sealed class ForecastCache : IForecastCache
{
    public const string Name = "Forecasts";
    public const string LastKnownName = "ForecastsLastKnown";

    private readonly NamedCache<Coordinates, Forecast> _cache;
    private readonly NamedCache<Coordinates, LastKnown<Forecast>> _lastKnown;

    public ForecastCache(NamedCache<Coordinates, Forecast> cache, NamedCache<Coordinates, LastKnown<Forecast>> lastKnown)
    {
        _cache = cache;
        _lastKnown = lastKnown;
    }

    public Forecast? Find(Coordinates coordinates)
    {
        return _cache.Find(coordinates);
    }

    public Forecast? FindLastKnown(Coordinates coordinates)
    {
        return _lastKnown.Find(coordinates)?.Value;
    }

    public void Store(Coordinates coordinates, Forecast forecast)
    {
        _cache.Store(coordinates, forecast);
        _lastKnown.Store(coordinates, new LastKnown<Forecast>(forecast));
    }
}

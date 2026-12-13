using Maps.Contracts;
using Maps.Core;
using Maps.Core.UserPositions;
using Shared.Infrastructure.Caching;

namespace Maps.Infrastructure;

internal sealed class PlaceCache : IPlaceCache
{
    public const string Name = "Places";
    public const string LastKnownName = "PlacesLastKnown";

    private readonly NamedCache<Coordinates, Place> _cache;
    private readonly NamedCache<Coordinates, LastKnown<Place>> _lastKnown;

    public PlaceCache(NamedCache<Coordinates, Place> cache, NamedCache<Coordinates, LastKnown<Place>> lastKnown)
    {
        _cache = cache;
        _lastKnown = lastKnown;
    }

    public Place? Find(Coordinates coordinates)
    {
        return _cache.Find(coordinates);
    }

    public Place? FindLastKnown(Coordinates coordinates)
    {
        return _lastKnown.Find(coordinates)?.Value;
    }

    public void Store(Coordinates coordinates, Place place)
    {
        _cache.Store(coordinates, place);
        _lastKnown.Store(coordinates, new LastKnown<Place>(place));
    }
}

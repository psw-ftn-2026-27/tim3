using Maps.Contracts;
using Maps.Core;
using Maps.Core.UserPositions;
using Shared.Infrastructure.Caching;

namespace Maps.Infrastructure;

internal sealed class PlaceCache : IPlaceCache
{
    public const string Name = "Places";

    private readonly NamedCache<Coordinates, Place> _cache;

    public PlaceCache(NamedCache<Coordinates, Place> cache)
    {
        _cache = cache;
    }

    public Place? Find(Coordinates coordinates)
    {
        return _cache.Find(coordinates);
    }

    public void Store(Coordinates coordinates, Place place)
    {
        _cache.Store(coordinates, place);
    }
}

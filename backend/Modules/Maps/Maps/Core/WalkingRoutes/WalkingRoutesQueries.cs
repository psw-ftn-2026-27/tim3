using Shared.Domain.Exceptions;

namespace Maps.Core.WalkingRoutes;

public sealed class WalkingRoutesQueries
{
    private readonly IRoutingService _routing;
    private readonly IWalkingRouteCache _cache;

    public WalkingRoutesQueries(IRoutingService routing, IWalkingRouteCache cache)
    {
        _routing = routing;
        _cache = cache;
    }

    public async Task<WalkingRouteDto> GetAsync(IReadOnlyList<LocationDto> locations)
    {
        var route = new RouteLocations(locations);

        var cached = _cache.Find(route);
        if (cached is not null)
        {
            return cached;
        }

        // Čuva se samo pronađena putanja; posle odgovora „puta nema“ ili neuspelog zahteva
        // sledeći zahtev ponovo pita servis.
        var found = await _routing.FindWalkingRouteAsync(route)
            ?? throw new NotFoundException("No walking route connects the given locations.");
        _cache.Store(route, found);

        return found;
    }
}

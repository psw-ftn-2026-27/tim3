using Shared.Domain.Exceptions;
using Shared.Infrastructure.ExternalServices;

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
        var result = await _routing.FindWalkingRouteAsync(route);
        if (result.Outcome == ExternalServiceOutcome.NoResult)
        {
            throw new NotFoundException("No walking route connects the given locations.");
        }
        if (result.Outcome == ExternalServiceOutcome.Unavailable)
        {
            throw new ServiceUnavailableException("The routing service is currently unavailable.");
        }

        var found = result.Value!;
        _cache.Store(route, found);
        return found;
    }
}

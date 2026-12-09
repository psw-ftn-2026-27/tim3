using Shared.Domain.Exceptions;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Core.WalkingRoutes;

public sealed class WalkingRoutesQueries
{
    private readonly IRoutingService _routing;
    private readonly IWalkingRouteCache _cache;
    private readonly SingleFlight<RouteLocations, ExternalServiceResult<WalkingRouteDto>> _calls;

    public WalkingRoutesQueries(
        IRoutingService routing,
        IWalkingRouteCache cache,
        SingleFlight<RouteLocations, ExternalServiceResult<WalkingRouteDto>> calls)
    {
        _routing = routing;
        _cache = cache;
        _calls = calls;
    }

    public async Task<WalkingRouteDto> GetAsync(IReadOnlyList<LocationDto> locations)
    {
        var route = new RouteLocations(locations);

        var cached = _cache.Find(route);
        if (cached is not null)
        {
            return cached;
        }

        // Zahtevi za istu putanju koji stignu dok je poziv u toku čekaju taj poziv umesto da prave svoj.
        var result = await _calls.RunOnceAsync(route, () => FindAndStoreAsync(route));
        if (result.Outcome == ExternalServiceOutcome.NoResult)
        {
            throw new NotFoundException("No walking route connects the given locations.");
        }
        if (result.Outcome == ExternalServiceOutcome.Unavailable)
        {
            // Kad servis ne radi ili je kvota potrošena, ranije pronađena putanja je bolja od greške.
            // Servis bez ključa nikad nije odgovorio, pa za njega poslednjeg poznatog odgovora nema.
            var serviceIsDown = result.Reason is ExternalServiceUnavailableReason.Unavailable
                or ExternalServiceUnavailableReason.QuotaExhausted;
            var lastKnown = serviceIsDown ? _cache.FindLastKnown(route) : null;
            if (lastKnown is null)
            {
                throw new ServiceUnavailableException("The routing service is currently unavailable.");
            }

            return lastKnown with { IsStale = true };
        }

        return result.Value!;
    }

    // Čuva se samo pronađena putanja; posle odgovora „puta nema“ ili neuspelog zahteva
    // sledeći zahtev ponovo pita servis. Upis je deo poziva, pa je putanja u kešu pre nego
    // što čekajući zahtevi dobiju rezultat.
    private async Task<ExternalServiceResult<WalkingRouteDto>> FindAndStoreAsync(RouteLocations route)
    {
        var result = await _routing.FindWalkingRouteAsync(route);
        if (result.Outcome == ExternalServiceOutcome.Success)
        {
            _cache.Store(route, result.Value!);
        }

        return result;
    }
}

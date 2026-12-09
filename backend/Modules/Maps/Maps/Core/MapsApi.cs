using Maps.Contracts;
using Maps.Core.UserPositions;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Core;

internal sealed class MapsApi : IMapsApi
{
    // Dve decimale su oko jednog kilometra: tačke tako blizu dele isti grad, pa i isti unos keša.
    private const int PlaceDecimals = 2;

    private readonly IUserPositionReadRepository _userPositionReadRepository;
    private readonly IReverseGeocodingService _reverseGeocoding;
    private readonly IPlaceCache _placeCache;
    private readonly SingleFlight<Coordinates, ExternalServiceResult<Place>> _calls;

    public MapsApi(
        IUserPositionReadRepository userPositionReadRepository,
        IReverseGeocodingService reverseGeocoding,
        IPlaceCache placeCache,
        SingleFlight<Coordinates, ExternalServiceResult<Place>> calls)
    {
        _userPositionReadRepository = userPositionReadRepository;
        _reverseGeocoding = reverseGeocoding;
        _placeCache = placeCache;
        _calls = calls;
    }

    public async Task<CurrentPosition?> GetCurrentPositionAsync(Guid userId)
    {
        var position = await _userPositionReadRepository.GetByUserIdAsync(userId);
        return position is null
            ? null
            : new CurrentPosition(position.Latitude, position.Longitude, position.SetAt);
    }

    public async Task<PlaceLookup> FindPlaceAsync(double latitude, double longitude)
    {
        // Opseg se proverava na koordinatama kako su poslate, pre zaokruživanja, pa 90.004 ne prolazi kao 90.
        var asked = new Coordinates(latitude, longitude);

        // Servis se pita za zaokružene koordinate, da bi odgovor u kešu važio za ceo svoj ključ.
        var coordinates = new Coordinates(
            Math.Round(asked.Latitude, PlaceDecimals), Math.Round(asked.Longitude, PlaceDecimals));

        var cached = _placeCache.Find(coordinates);
        if (cached is not null)
        {
            return PlaceLookup.Found(cached);
        }

        // Pozivi za isto mesto koji stignu dok je poziv u toku čekaju taj poziv umesto da prave svoj.
        var result = await _calls.RunOnceAsync(coordinates, () => FindAndStoreAsync(coordinates));
        if (result.Outcome == ExternalServiceOutcome.NoResult)
        {
            return PlaceLookup.NoPlace();
        }
        if (result.Outcome == ExternalServiceOutcome.Unavailable)
        {
            // Kad servis ne radi ili je kvota potrošena, vraća se ranije pronađeno mesto, bez oznake:
            // ime grada ne zastareva, a modul koji pita kroz ugovor ne zna da keš postoji.
            var serviceIsDown = result.Reason is ExternalServiceUnavailableReason.Unavailable
                or ExternalServiceUnavailableReason.QuotaExhausted;
            var lastKnown = serviceIsDown ? _placeCache.FindLastKnown(coordinates) : null;
            return lastKnown is null ? PlaceLookup.Unavailable() : PlaceLookup.Found(lastKnown);
        }

        return PlaceLookup.Found(result.Value!);
    }

    // Čuva se samo pronađeno mesto; posle odgovora „mesta nema“ ili nedostupnog servisa
    // sledeći poziv ponovo pita servis. Upis je deo poziva, pa je mesto u kešu pre nego
    // što čekajući pozivi dobiju rezultat.
    private async Task<ExternalServiceResult<Place>> FindAndStoreAsync(Coordinates coordinates)
    {
        var result = await _reverseGeocoding.FindPlaceAsync(coordinates);
        if (result.Outcome == ExternalServiceOutcome.Success)
        {
            _placeCache.Store(coordinates, result.Value!);
        }

        return result;
    }
}

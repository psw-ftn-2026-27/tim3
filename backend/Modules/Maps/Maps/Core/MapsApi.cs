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

    public MapsApi(
        IUserPositionReadRepository userPositionReadRepository,
        IReverseGeocodingService reverseGeocoding,
        IPlaceCache placeCache)
    {
        _userPositionReadRepository = userPositionReadRepository;
        _reverseGeocoding = reverseGeocoding;
        _placeCache = placeCache;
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

        // Čuva se samo pronađeno mesto; posle odgovora „mesta nema“ ili nedostupnog servisa
        // sledeći poziv ponovo pita servis.
        var result = await _reverseGeocoding.FindPlaceAsync(coordinates);
        if (result.Outcome == ExternalServiceOutcome.NoResult)
        {
            return PlaceLookup.NoPlace();
        }
        if (result.Outcome == ExternalServiceOutcome.Unavailable)
        {
            return PlaceLookup.Unavailable();
        }

        var found = result.Value!;
        _placeCache.Store(coordinates, found);
        return PlaceLookup.Found(found);
    }
}

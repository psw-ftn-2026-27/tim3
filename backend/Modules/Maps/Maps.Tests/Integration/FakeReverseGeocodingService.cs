using Maps.Contracts;
using Maps.Core;
using Maps.Core.UserPositions;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Tests.Integration;

public sealed class FakeReverseGeocodingService : IReverseGeocodingService
{
    public static readonly Coordinates OpenSea = new(43.00, 16.00);

    // A place at this point finds the service unavailable, as when Nominatim does not answer.
    public static readonly Coordinates OutOfService = new(44.00, 20.00);

    public static readonly Place NoviSad = new("Novi Sad", "Srbija");

    private int _calls;

    // Broj poziva je opterećenje koje bi pravi Nominatim video; testovi keša ga porede pre i posle poziva.
    public int Calls => _calls;

    // Pamti koordinate poslednjeg poziva, da testovi provere šta je stiglo do servisa.
    public Coordinates? LastAsked { get; private set; }

    public Task<ExternalServiceResult<Place>> FindPlaceAsync(Coordinates coordinates)
    {
        Interlocked.Increment(ref _calls);
        LastAsked = coordinates;
        if (coordinates == OutOfService)
        {
            return Task.FromResult(ExternalServiceResult<Place>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        }

        var found = coordinates == OpenSea
            ? ExternalServiceResult<Place>.NoResult()
            : ExternalServiceResult<Place>.Success(NoviSad);
        return Task.FromResult(found);
    }
}

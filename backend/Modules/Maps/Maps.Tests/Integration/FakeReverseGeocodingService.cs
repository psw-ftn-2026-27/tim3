using Maps.Contracts;
using Maps.Core;
using Maps.Core.UserPositions;

namespace Maps.Tests.Integration;

public sealed class FakeReverseGeocodingService : IReverseGeocodingService
{
    public static readonly Coordinates OpenSea = new(43.00, 16.00);

    public static readonly Place NoviSad = new("Novi Sad", "Srbija");

    private int _calls;

    // Broj poziva je opterećenje koje bi pravi Nominatim video; testovi keša ga porede pre i posle poziva.
    public int Calls => _calls;

    // Pamti koordinate poslednjeg poziva, da testovi provere šta je stiglo do servisa.
    public Coordinates? LastAsked { get; private set; }

    public Task<Place?> FindPlaceAsync(Coordinates coordinates)
    {
        Interlocked.Increment(ref _calls);
        LastAsked = coordinates;
        var found = coordinates == OpenSea ? null : NoviSad;
        return Task.FromResult(found);
    }
}

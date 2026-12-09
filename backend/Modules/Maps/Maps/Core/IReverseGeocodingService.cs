using Maps.Contracts;
using Maps.Core.UserPositions;

namespace Maps.Core;

public interface IReverseGeocodingService
{
    Task<Place?> FindPlaceAsync(Coordinates coordinates);
}

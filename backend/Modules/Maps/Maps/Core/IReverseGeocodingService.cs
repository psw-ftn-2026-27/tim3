using Maps.Contracts;
using Maps.Core.UserPositions;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Core;

public interface IReverseGeocodingService
{
    Task<ExternalServiceResult<Place>> FindPlaceAsync(Coordinates coordinates);
}

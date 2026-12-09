using Maps.Contracts;
using Maps.Core.UserPositions;

namespace Maps.Core;

public interface IPlaceCache
{
    Place? Find(Coordinates coordinates);

    // The place the geocoding service last found, kept longer than a fresh one, for when it cannot answer.
    Place? FindLastKnown(Coordinates coordinates);

    // Keeps the place both as fresh and as the last known one.
    void Store(Coordinates coordinates, Place place);
}

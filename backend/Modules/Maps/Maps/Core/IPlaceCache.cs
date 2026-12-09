using Maps.Contracts;
using Maps.Core.UserPositions;

namespace Maps.Core;

public interface IPlaceCache
{
    Place? Find(Coordinates coordinates);

    void Store(Coordinates coordinates, Place place);
}

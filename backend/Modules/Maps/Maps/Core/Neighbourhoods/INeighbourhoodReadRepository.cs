using Maps.Core.NeighbourhoodAuthoring;

namespace Maps.Core.Neighbourhoods;

public interface INeighbourhoodReadRepository
{
    Task<List<NeighbourhoodDto>> GetAllAsync();
}

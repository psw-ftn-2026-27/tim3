using Maps.Core.Neighbourhoods;

namespace Maps.Core.NeighbourhoodAuthoring;

public sealed class NeighbourhoodAuthoringQueries
{
    private readonly INeighbourhoodReadRepository _neighbourhoodReadRepository;

    public NeighbourhoodAuthoringQueries(INeighbourhoodReadRepository neighbourhoodReadRepository)
    {
        _neighbourhoodReadRepository = neighbourhoodReadRepository;
    }

    public Task<List<NeighbourhoodDto>> GetAllAsync()
    {
        return _neighbourhoodReadRepository.GetAllAsync();
    }
}

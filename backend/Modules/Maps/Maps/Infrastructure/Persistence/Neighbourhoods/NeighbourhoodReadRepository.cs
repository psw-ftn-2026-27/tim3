using Maps.Core.NeighbourhoodAuthoring;
using Maps.Core.Neighbourhoods;
using Microsoft.EntityFrameworkCore;

namespace Maps.Infrastructure.Persistence.Neighbourhoods;

internal sealed class NeighbourhoodReadRepository : INeighbourhoodReadRepository
{
    private readonly MapsDbContext _dbContext;

    public NeighbourhoodReadRepository(MapsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<NeighbourhoodDto>> GetAllAsync()
    {
        // The boundary is read whole and turned into points in memory. Projecting its points inside
        // the query makes the database unpack the JSON array, and it may return them in any order.
        var rows = await _dbContext.Neighbourhoods
            .AsNoTracking()
            .OrderBy(neighbourhood => neighbourhood.Name)
            .Select(neighbourhood => new { neighbourhood.Id, neighbourhood.Name, neighbourhood.Boundary })
            .ToListAsync();

        return rows
            .Select(row => new NeighbourhoodDto(
                row.Id,
                row.Name,
                row.Boundary.Points
                    .Select(point => new BoundaryPointDto(point.Latitude, point.Longitude))
                    .ToList()))
            .ToList();
    }
}

using Maps.Core.Neighbourhoods;
using Microsoft.EntityFrameworkCore;

namespace Maps.Infrastructure.Persistence.Neighbourhoods;

internal sealed class NeighbourhoodRepository : INeighbourhoodRepository
{
    private readonly MapsDbContext _dbContext;

    public NeighbourhoodRepository(MapsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Neighbourhood?> GetByIdAsync(Guid id)
    {
        return _dbContext.Neighbourhoods.SingleOrDefaultAsync(neighbourhood => neighbourhood.Id == id);
    }

    public Task<List<Neighbourhood>> GetAllAsync()
    {
        return _dbContext.Neighbourhoods.ToListAsync();
    }

    public void Add(Neighbourhood neighbourhood)
    {
        _dbContext.Neighbourhoods.Add(neighbourhood);
    }

    public void Remove(Neighbourhood neighbourhood)
    {
        _dbContext.Neighbourhoods.Remove(neighbourhood);
    }
}

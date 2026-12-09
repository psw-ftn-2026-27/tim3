using Exploration.Application.TourExecuting;
using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal sealed class TourExecutionReadRepository : ITourExecutionReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourExecutionReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Reached key points arrive with a later feature, so until then the next key point is the first one.
    // The projection selects only its name and location, so the secret never leaves the database.
    public Task<ActiveTourDto?> GetActiveAsync(Guid touristId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId && execution.Status == TourExecutionStatus.Active)
            .Join(_dbContext.Tours, execution => execution.TourId, tour => tour.Id, (execution, tour) => tour)
            .Select(tour => new ActiveTourDto(
                tour.Id,
                tour.Name,
                tour.KeyPoints
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => new NextKeyPointDto(
                        keyPoint.Name,
                        new GeoLocationDto(keyPoint.Location.Latitude, keyPoint.Location.Longitude)))
                    .FirstOrDefault()))
            .FirstOrDefaultAsync();
    }
}

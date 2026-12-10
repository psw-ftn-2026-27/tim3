using Exploration.Application.TourExecuting;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionReadRepository
{
    Task<ActiveTourDto?> GetActiveAsync(Guid touristId);
    Task<TourExecutionDto?> GetByIdAsync(Guid touristId, Guid executionId);
    Task<List<Guid>> GetCompleterIdsAsync(Guid tourId, List<Guid> userIds);
}

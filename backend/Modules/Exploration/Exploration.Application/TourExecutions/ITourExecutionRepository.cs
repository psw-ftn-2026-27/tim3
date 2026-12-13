using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionRepository
{
    Task<TourExecution?> GetActiveAsync(Guid touristId);
    Task<List<TourExecution>> GetAllOfTouristForTourAsync(Guid touristId, Guid tourId);
    void Add(TourExecution execution);
}

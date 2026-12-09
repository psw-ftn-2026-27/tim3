using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionRepository
{
    Task<List<TourExecution>> GetByTouristAsync(Guid touristId);
    Task<TourExecution?> GetActiveAsync(Guid touristId);
    void Add(TourExecution execution);
}

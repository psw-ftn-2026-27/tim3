using Exploration.Application.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecuting;

public sealed class TourExecutingQueries
{
    private readonly ITourExecutionReadRepository _tourExecutionReadRepository;

    public TourExecutingQueries(ITourExecutionReadRepository tourExecutionReadRepository)
    {
        _tourExecutionReadRepository = tourExecutionReadRepository;
    }

    public async Task<ActiveTourDto> GetActiveAsync(Guid touristId)
    {
        return await _tourExecutionReadRepository.GetActiveAsync(touristId)
            ?? throw new NotFoundException("You have no active tour.");
    }

    public async Task<TourExecutionDto> GetByIdAsync(Guid touristId, Guid executionId)
    {
        return await _tourExecutionReadRepository.GetByIdAsync(touristId, executionId)
            ?? throw new NotFoundException("Tour execution is unavailable.");
    }
}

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
}

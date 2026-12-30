using Exploration.Application.TourExecuting;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionReadRepository
{
    Task<ActiveTourDto?> GetActiveAsync(Guid touristId);
    Task<TourExecutionDto?> GetByIdAsync(Guid touristId, Guid executionId);
    Task<List<Guid>> GetCompleterIdsAsync(Guid tourId, List<Guid> userIds);
    Task<Dictionary<DateOnly, int>> CountStartedByDayAsync(DateOnly from, DateOnly to);
    Task<Dictionary<DateOnly, int>> CountCompletedByDayAsync(DateOnly from, DateOnly to);

    // Covers every combination of the given tourists and tours that has a run.
    Task<List<TourRunTimesDto>> GetRunTimesAsync(List<Guid> touristIds, List<Guid> tourIds);

    // Covers the runs started in the period. Tours without such a run are omitted.
    Task<List<TourRunCountsDto>> CountRunsByTourAsync(List<Guid> tourIds, DateOnly from, DateOnly to);

    // Each tour the tourist has completed at least once, ordered by name.
    Task<List<CompletedTourDto>> GetCompletedToursAsync(Guid touristId);

    // Each tourist and tour once, with the end of the run completed first.
    Task<List<TourCompletionDto>> GetAllCompletionsAsync();

    // Each tour once in which the tourist reached a key point in the period, from included, to not.
    Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid touristId, DateTime from, DateTime to);

    // Null when the execution is missing, belongs to another tourist or is not completed.
    Task<Guid?> GetCompletedTourIdAsync(Guid touristId, Guid executionId);
}

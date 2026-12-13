using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecuting;

public sealed record TourExecutionDto(
    string TourName,
    TourExecutionStatus Status,
    DateTime? EndedAt,
    List<ReachedKeyPointDto> ReachedKeyPoints);

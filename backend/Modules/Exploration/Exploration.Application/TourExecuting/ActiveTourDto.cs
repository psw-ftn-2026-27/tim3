namespace Exploration.Application.TourExecuting;

public sealed record ActiveTourDto(
    Guid ExecutionId,
    Guid TourId,
    string TourName,
    List<ReachedKeyPointDto> ReachedKeyPoints,
    NextKeyPointDto? NextKeyPoint);

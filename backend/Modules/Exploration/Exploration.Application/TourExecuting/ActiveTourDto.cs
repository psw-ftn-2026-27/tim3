namespace Exploration.Application.TourExecuting;

// IsPurchased tells the page where to go after the tour is abandoned: a tourist on a trial has
// no purchased tour page to return to.
public sealed record ActiveTourDto(
    Guid ExecutionId,
    Guid TourId,
    string TourName,
    List<ReachedKeyPointDto> ReachedKeyPoints,
    NextKeyPointDto? NextKeyPoint,
    bool IsPurchased = false);

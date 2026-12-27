namespace Exploration.Application.TourExecutions;

// The times of the run completed first are null when the tourist has not completed the tour.
public sealed record TourRunTimesDto(
    Guid TouristId,
    Guid TourId,
    DateTime FirstStartedAt,
    DateTime? CompletedRunStartedAt,
    DateTime? CompletedRunEndedAt);

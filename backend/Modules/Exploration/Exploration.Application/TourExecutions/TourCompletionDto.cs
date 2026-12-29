namespace Exploration.Application.TourExecutions;

public sealed record TourCompletionDto(Guid TouristId, Guid TourId, DateTime FirstCompletedAt);

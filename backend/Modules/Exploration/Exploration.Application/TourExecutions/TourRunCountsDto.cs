namespace Exploration.Application.TourExecutions;

public sealed record TourRunCountsDto(Guid TourId, int StartedTourists, int CompletedTourists);

namespace Exploration.Application.TourExecuting;

public sealed record ActiveTourDto(Guid TourId, string TourName, NextKeyPointDto? NextKeyPoint);

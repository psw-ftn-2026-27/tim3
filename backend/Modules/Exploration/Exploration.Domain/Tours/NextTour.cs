namespace Exploration.Domain.Tours;

public sealed record NextTour(Guid TourId, NextTourReason Reason);

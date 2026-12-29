namespace Exploration.Contracts;

// When a user completed a tour for the first time (UTC).
public sealed record TourCompletion(Guid UserId, Guid TourId, DateTime FirstCompletedAt);

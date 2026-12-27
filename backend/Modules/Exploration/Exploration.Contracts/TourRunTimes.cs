namespace Exploration.Contracts;

// When a user first started a tour, and when the run they completed first started and ended (UTC).
// The completed run need not be the first one. A time that does not exist is null.
public sealed record TourRunTimes(
    Guid UserId,
    Guid TourId,
    DateTime? FirstStartedAt,
    DateTime? CompletedRunStartedAt,
    DateTime? CompletedRunEndedAt);

namespace Recommendations.Contracts;

// A tour that users often complete next, and how many of them did. Never fewer than 3 users.
public sealed record CommonNextTour(Guid TourId, int UserCount);

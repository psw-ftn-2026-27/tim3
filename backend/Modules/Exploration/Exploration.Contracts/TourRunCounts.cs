namespace Exploration.Contracts;

// How many users started a tour in a period (days in UTC), and how many of them have completed, up to
// now, a run they started in it. A user counts once, however many times they ran the tour.
public sealed record TourRunCounts(
    Guid TourId,
    string Name,
    TourPublicationStatus Status,
    int StartedUsers,
    int CompletedUsers);

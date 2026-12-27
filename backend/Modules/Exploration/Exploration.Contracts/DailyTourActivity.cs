namespace Exploration.Contracts;

// How many tours were started and how many were completed on one day (UTC). A tour started on one
// day and completed on another counts once in each. An abandoned tour is not completed.
public sealed record DailyTourActivity(DateOnly Date, int StartedTours, int CompletedTours);

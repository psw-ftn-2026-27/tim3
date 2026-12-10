using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Reviews;

// Whether a tourist may review a tour depends on their access, their executions of the tour and
// their existing review, so the rules live here rather than in a single aggregate. The current
// time is passed in, so the seven-day limit does not depend on when the code runs.
public sealed class ReviewPolicy
{
    private const double MinimumCompletionPercentage = 35;
    private static readonly TimeSpan MaximumTimeSinceLastActivity = TimeSpan.FromDays(7);

    public Review Write(TourAccess access, Tour tour, List<TourExecution> executions, Review? existingReview,
        Guid touristId, Rating rating, string comment, List<ReviewImage> images, DateTime now)
    {
        EnsureMayReview(access, tour, executions, now);
        if (existingReview is not null)
        {
            throw new DomainException("You have already reviewed this tour. Edit your review instead.");
        }

        var completionPercentage = executions.Max(execution => execution.CompletionPercentage(tour.KeyPoints.Count));
        return new Review(tour.Id, touristId, rating, comment, images, now, completionPercentage);
    }

    public void Edit(TourAccess access, Review review, Tour tour, List<TourExecution> executions,
        Rating rating, string comment, List<ReviewImage> images, DateTime now)
    {
        EnsureMayReview(access, tour, executions, now);

        review.Edit(rating, comment, images, now);
    }

    private static void EnsureMayReview(TourAccess access, Tour tour, List<TourExecution> executions, DateTime now)
    {
        if (!access.IsFull)
        {
            throw new DomainException("Only a tourist who bought the tour can review it.");
        }
        if (executions.Count == 0)
        {
            throw new DomainException("Only a tourist who has taken the tour can review it.");
        }
        if (executions.All(execution => execution.CompletionPercentage(tour.KeyPoints.Count) <= MinimumCompletionPercentage))
        {
            throw new DomainException($"A tour can be reviewed only after more than {MinimumCompletionPercentage}% of it is completed.");
        }

        var lastExecution = executions.MaxBy(execution => execution.StartedAt)!;
        if (now - lastExecution.LastActivity > MaximumTimeSinceLastActivity)
        {
            throw new DomainException("A tour can be reviewed only within a week of the last activity on it.");
        }
    }
}

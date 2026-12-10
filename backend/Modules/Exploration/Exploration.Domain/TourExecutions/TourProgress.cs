using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// Choosing the next key point and checking how close the tourist is needs both the execution and
// the tour, so the rule lives here rather than in either aggregate. On a trial only the free key
// points can be reached; once access is full, the tourist goes on from the first unreached one.
public sealed class TourProgress
{
    private const double ReachDistanceInMetres = 50;

    public void Check(TourExecution execution, Tour tour, GeoLocation position, TourAccess access)
    {
        if (access.IsNone)
        {
            throw new DomainException("Your trial has expired. Buy the tour to continue.");
        }

        execution.RegisterActivity();

        var unreached = tour.KeyPoints
            .OrderBy(keyPoint => keyPoint.Order)
            .Where(keyPoint => execution.Completions.All(completion => completion.KeyPointId != keyPoint.Id))
            .ToList();
        if (unreached.Count == 0)
        {
            return;
        }

        var next = unreached[0];
        if (access.Covers(next.Order) && position.DistanceTo(next.Location) <= ReachDistanceInMetres)
        {
            execution.ReachKeyPoint(next.Id, unreached.Count == 1);
        }
    }
}

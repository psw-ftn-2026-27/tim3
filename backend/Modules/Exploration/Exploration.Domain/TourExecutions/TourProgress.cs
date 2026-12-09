using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// Choosing the next key point and checking how close the tourist is needs both the execution and
// the tour, so the rule lives here rather than in either aggregate.
public sealed class TourProgress
{
    private const double ReachDistanceInMetres = 50;

    public void Check(TourExecution execution, Tour tour, GeoLocation position)
    {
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
        if (position.DistanceTo(next.Location) <= ReachDistanceInMetres)
        {
            execution.ReachKeyPoint(next.Id, unreached.Count == 1);
        }
    }
}

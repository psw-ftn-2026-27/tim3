using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// A tourist may have at most one active tour. The rule spans all of the tourist's executions,
// so it lives here rather than in a single execution.
public sealed class TourStart
{
    public TourExecution Start(Guid touristId, Guid tourId, GeoLocation position,
        IReadOnlyList<TourExecution> touristExecutions)
    {
        if (touristExecutions.Any(execution => execution.Status == TourExecutionStatus.Active))
        {
            throw new DomainException("You already have an active tour. Continue it or abandon it first.");
        }

        return new TourExecution(touristId, tourId, position);
    }
}

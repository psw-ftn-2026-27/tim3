using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// A tourist may have at most one active tour. The rule spans the tourist's executions,
// so it lives here rather than in a single execution.
public sealed class TourStart
{
    public TourExecution Start(Guid touristId, Guid tourId, GeoLocation position, TourExecution? activeExecution)
    {
        if (activeExecution is not null)
        {
            throw new DomainException("You already have an active tour. Continue it or abandon it first.");
        }

        return new TourExecution(touristId, tourId, position);
    }
}

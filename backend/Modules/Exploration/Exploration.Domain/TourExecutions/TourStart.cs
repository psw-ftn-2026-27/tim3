using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// A tourist may have at most one active tour, and only a tour they have access to. The rules span
// the tourist's executions and their access, so they live here rather than in a single execution.
public sealed class TourStart
{
    public TourExecution Start(
        Guid touristId, Guid tourId, GeoLocation position, TourExecution? activeExecution, TourAccess access)
    {
        if (access.IsNone)
        {
            throw new DomainException("You have no access to this tour. Buy it to start it.");
        }
        if (activeExecution is not null)
        {
            throw new DomainException("You already have an active tour. Continue it or abandon it first.");
        }

        return new TourExecution(touristId, tourId, position);
    }
}

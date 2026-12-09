using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// One tourist's run through one tour, from its start until it is abandoned or completed.
// The tour and the tourist are referred to by ID only.
public sealed class TourExecution : AggregateRoot
{
    public Guid TouristId { get; private set; }
    public Guid TourId { get; private set; }
    public TourExecutionStatus Status { get; private set; }
    public GeoLocation StartPosition { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }

    private TourExecution()
    {
        StartPosition = null!;
    }

    public TourExecution(Guid touristId, Guid tourId, GeoLocation startPosition) : base(Guid.NewGuid())
    {
        TouristId = touristId;
        TourId = tourId;
        StartPosition = startPosition;
        Status = TourExecutionStatus.Active;
        StartedAt = DateTime.UtcNow;
    }

    public void Abandon()
    {
        if (Status != TourExecutionStatus.Active)
        {
            throw new DomainException("Only an active tour can be abandoned.");
        }

        Status = TourExecutionStatus.Abandoned;
        EndedAt = DateTime.UtcNow;
    }
}

using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// One tourist's run through one tour, from its start until it is abandoned or completed.
// The tour and the tourist are referred to by ID only.
public sealed class TourExecution : AggregateRoot
{
    private readonly List<KeyPointCompletion> _completions = [];

    public Guid TouristId { get; private set; }
    public Guid TourId { get; private set; }
    public TourExecutionStatus Status { get; private set; }
    public GeoLocation StartPosition { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public DateTime LastActivity { get; private set; }
    public IReadOnlyList<KeyPointCompletion> Completions => _completions;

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
        LastActivity = StartedAt;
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

    public void RegisterActivity()
    {
        if (Status != TourExecutionStatus.Active)
        {
            throw new DomainException("Only an active tour can be checked.");
        }

        LastActivity = DateTime.UtcNow;
    }

    // Reaching the last key point completes the tour, so a completed tour has every key point reached.
    public void ReachKeyPoint(Guid keyPointId, bool isLast)
    {
        if (Status != TourExecutionStatus.Active)
        {
            throw new DomainException("Key points can be reached only on an active tour.");
        }

        var now = DateTime.UtcNow;
        _completions.Add(new KeyPointCompletion(keyPointId, now));
        if (isLast)
        {
            Status = TourExecutionStatus.Completed;
            EndedAt = now;
        }
    }

    // The tour holds the key points, so their count is passed in. A key point reached twice counts once.
    public double CompletionPercentage(int keyPointCount)
    {
        if (keyPointCount == 0)
        {
            return 0;
        }

        var reachedKeyPoints = _completions.Select(completion => completion.KeyPointId).Distinct().Count();
        return reachedKeyPoints * 100.0 / keyPointCount;
    }
}

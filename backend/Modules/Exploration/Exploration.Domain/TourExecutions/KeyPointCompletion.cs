namespace Exploration.Domain.TourExecutions;

// A key point the tourist reached during an execution. The key point is referred to by ID only,
// because it belongs to the tour.
public sealed record KeyPointCompletion
{
    public Guid KeyPointId { get; private init; }
    public DateTime ReachedAt { get; private init; }

    private KeyPointCompletion() { }

    internal KeyPointCompletion(Guid keyPointId, DateTime reachedAt)
    {
        KeyPointId = keyPointId;
        ReachedAt = reachedAt;
    }
}

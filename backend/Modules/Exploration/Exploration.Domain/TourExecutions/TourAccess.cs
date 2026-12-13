namespace Exploration.Domain.TourExecutions;

// What a tourist may do with a tour: everything when they own it, the first free key points by
// the tour's order while their trial is active, and nothing otherwise.
public sealed record TourAccess
{
    public bool IsFull { get; }
    public int FreeKeyPoints { get; }

    private TourAccess(bool isFull, int freeKeyPoints)
    {
        IsFull = isFull;
        FreeKeyPoints = freeKeyPoints;
    }

    public static TourAccess Full()
    {
        return new TourAccess(true, 0);
    }

    public static TourAccess Trial(int freeKeyPoints)
    {
        return new TourAccess(false, freeKeyPoints);
    }

    public static TourAccess None()
    {
        return new TourAccess(false, 0);
    }

    public bool IsNone => !IsFull && FreeKeyPoints == 0;

    // The order of a key point starts at 1.
    public bool Covers(int keyPointOrder)
    {
        return IsFull || keyPointOrder <= FreeKeyPoints;
    }
}

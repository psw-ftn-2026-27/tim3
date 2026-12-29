namespace Recommendations.Core.UserGraph;

// How many users completed one tour as the first one after another. A user counts once.
public sealed record TourTransition(Guid FromTourId, Guid ToTourId, int UserCount)
{
    private const int MinUserCount = 3;

    // P2, P4, P5: a transition made by fewer users is neither a reason for a suggestion nor shown,
    // because it could reveal what a single person did.
    public bool IsFrequent => UserCount >= MinUserCount;
}

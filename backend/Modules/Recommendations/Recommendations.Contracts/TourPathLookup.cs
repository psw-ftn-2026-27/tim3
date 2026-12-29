namespace Recommendations.Contracts;

// The frequent continuations of a tour, possibly none, or the links are not available right now.
public sealed record TourPathLookup(TourLookupStatus Status, List<TourPath> Paths)
{
    public static TourPathLookup Available(List<TourPath> paths)
    {
        return new TourPathLookup(TourLookupStatus.Available, paths);
    }

    public static TourPathLookup Unavailable()
    {
        return new TourPathLookup(TourLookupStatus.Unavailable, []);
    }
}

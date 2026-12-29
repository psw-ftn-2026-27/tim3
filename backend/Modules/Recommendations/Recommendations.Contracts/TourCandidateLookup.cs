namespace Recommendations.Contracts;

// The answer to "which tour could this user take after this one": the candidates of both sources,
// possibly none, with the tours the user dismissed, or the links are not available right now.
// Unavailable links are an answer, not an exception.
public sealed record TourCandidateLookup(
    TourLookupStatus Status,
    List<CommonNextTour> CommonNextTours,
    List<Guid> PopularTourIds,
    List<Guid> DismissedTourIds)
{
    public static TourCandidateLookup Available(
        List<CommonNextTour> commonNextTours, List<Guid> popularTourIds, List<Guid> dismissedTourIds)
    {
        return new TourCandidateLookup(
            TourLookupStatus.Available, commonNextTours, popularTourIds, dismissedTourIds);
    }

    public static TourCandidateLookup Unavailable()
    {
        return new TourCandidateLookup(TourLookupStatus.Unavailable, [], [], []);
    }
}

namespace Exploration.Contracts;

// The only part of Exploration other modules may see. A tour appears here only by its ID.
public interface IExplorationApi
{
    // The author of the tour, or null when no tour has that ID.
    Task<Guid?> GetTourAuthorIdAsync(Guid tourId);

    // Only published tours are available. Missing tours are unavailable.
    Task<bool> GetTourAvailabilityAsync(Guid tourId);

    // Names of the tours with these IDs, whatever their status, so a tour archived later still
    // shows its name. Missing tours are omitted.
    Task<List<TourName>> GetTourNamesAsync(List<Guid> tourIds);

    // Published tours whose name contains the text, ignoring case, ordered by name. An empty
    // text matches every published tour.
    Task<TourNameSearchResult> SearchPublishedToursAsync(string text, int page, int pageSize);

    // Those of the given users who have completed the tour, each once. Users who have not are omitted.
    Task<List<Guid>> GetTourCompletersAsync(Guid tourId, List<Guid> userIds);

    // Where the published tours with these IDs start: the location of their first key point. A tour
    // whose first key point is hidden before purchase is omitted, as are unpublished and missing tours.
    Task<List<TourStartLocation>> GetTourStartLocationsAsync(List<Guid> tourIds);

    // Tour activity of the whole platform by day, both dates included. Days without activity are omitted.
    Task<List<DailyTourActivity>> GetDailyTourActivityAsync(DateOnly from, DateOnly to);

    // When the given users ran the given tours, up to now. Every given pair is returned once, also
    // when the user never started the tour, and no other pair is returned.
    Task<List<TourRunTimes>> GetTourRunTimesAsync(List<UserTour> userTours);

    // Published and archived tours whose name contains the text, ignoring case, with how many users ran
    // them in the period, both dates included. An empty text matches all of them. A tour nobody started
    // in the period is returned with zeros.
    Task<List<TourRunCounts>> SearchTourRunCountsAsync(string text, DateOnly from, DateOnly to);

    // The tours the user has completed, each once and whatever their status now, ordered by name.
    Task<List<CompletedTour>> GetCompletedToursAsync(Guid userId);

    // Every tour completed by every user, each pair once with the time of the first completed run,
    // whatever the tour's status now. For the module that builds recommendations from it.
    Task<List<TourCompletion>> GetAllTourCompletionsAsync();

    // The tours in which the user reached at least one key point in the period, each once and whatever
    // their status now. The times are UTC; from is included and to is not, so a key point reached on the
    // border falls into one period only.
    Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid userId, DateTime from, DateTime to);
}

using Exploration.Contracts;
using Social.Tests.Integration.Seeds;

namespace Social.Tests.Integration;

// Stands in for Exploration at the contract boundary, so Social's tests control which tours
// exist and which are published without seeding another module's database. Mirrors the real
// contract's semantics: only published tours are available, names are returned whatever the
// status, and the search matches published names by substring, ignoring case, ordered by name.
public sealed class FakeExplorationApi : IExplorationApi
{
    public Task<Guid?> GetTourAuthorIdAsync(Guid tourId)
    {
        return Task.FromResult<Guid?>(null);
    }

    public Task<bool> GetTourAvailabilityAsync(Guid tourId)
    {
        return Task.FromResult(TourStubSeed.All.Any(tour => tour.Id == tourId && tour.Published));
    }

    public Task<List<TourName>> GetTourNamesAsync(List<Guid> tourIds)
    {
        var names = TourStubSeed.All
            .Where(tour => tourIds.Contains(tour.Id))
            .Select(tour => new TourName(tour.Id, tour.Name))
            .ToList();
        return Task.FromResult(names);
    }

    public Task<TourNameSearchResult> SearchPublishedToursAsync(string text, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var matches = TourStubSeed.All
            .Where(tour => tour.Published && tour.Name.Contains(text ?? "", StringComparison.OrdinalIgnoreCase))
            .OrderBy(tour => tour.Name)
            .ToList();

        var items = matches
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(tour => new TourName(tour.Id, tour.Name))
            .ToList();

        return Task.FromResult(new TourNameSearchResult(items, matches.Count));
    }

    public Task<List<Guid>> GetTourCompletersAsync(Guid tourId, List<Guid> userIds)
    {
        var completers = TourCompletionStubSeed.All
            .Where(completion => completion.TourId == tourId && userIds.Contains(completion.UserId))
            .Select(completion => completion.UserId)
            .ToList();
        return Task.FromResult(completers);
    }

    public Task<List<TourStartLocation>> GetTourStartLocationsAsync(List<Guid> tourIds)
    {
        return Task.FromResult(new List<TourStartLocation>());
    }

    public Task<List<DailyTourActivity>> GetDailyTourActivityAsync(DateOnly from, DateOnly to)
    {
        return Task.FromResult(new List<DailyTourActivity>());
    }

    public Task<List<TourRunTimes>> GetTourRunTimesAsync(List<UserTour> userTours)
    {
        return Task.FromResult(new List<TourRunTimes>());
    }

    public Task<List<TourRunCounts>> SearchTourRunCountsAsync(string text, DateOnly from, DateOnly to)
    {
        return Task.FromResult(new List<TourRunCounts>());
    }

    public Task<List<CompletedTour>> GetCompletedToursAsync(Guid userId)
    {
        var tours = CompletedTourStubSeed.All
            .Where(entry => entry.UserId == userId)
            .Select(entry => entry.Tour)
            .OrderBy(tour => tour.Name)
            .ToList();
        return Task.FromResult(tours);
    }

    public Task<List<TourCompletion>> GetAllTourCompletionsAsync()
    {
        return Task.FromResult(new List<TourCompletion>());
    }

    public Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid userId, DateTime from, DateTime to) =>
        throw new NotSupportedException();
}

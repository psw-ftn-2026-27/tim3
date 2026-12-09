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

    // No Social test relies on completers yet, so nobody has completed any tour.
    public Task<List<Guid>> GetTourCompletersAsync(Guid tourId, List<Guid> userIds)
    {
        return Task.FromResult(new List<Guid>());
    }
}

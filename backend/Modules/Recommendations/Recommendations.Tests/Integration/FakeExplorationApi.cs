using Exploration.Contracts;
using Recommendations.Tests.Integration.Seeds;

namespace Recommendations.Tests.Integration;

// Stands in for Exploration at the contract boundary, like FakeSocialApi for Social. Recommendations
// reads only the completed tours.
public sealed class FakeExplorationApi : IExplorationApi
{
    public Task<List<TourCompletion>> GetAllTourCompletionsAsync()
    {
        return Task.FromResult(TourLinkStubSeed.Completions.ToList());
    }

    public Task<Guid?> GetTourAuthorIdAsync(Guid tourId) => throw new NotSupportedException();

    public Task<bool> GetTourAvailabilityAsync(Guid tourId) => throw new NotSupportedException();

    public Task<List<TourName>> GetTourNamesAsync(List<Guid> tourIds) => throw new NotSupportedException();

    public Task<TourNameSearchResult> SearchPublishedToursAsync(string text, int page, int pageSize) =>
        throw new NotSupportedException();

    public Task<List<Guid>> GetTourCompletersAsync(Guid tourId, List<Guid> userIds) =>
        throw new NotSupportedException();

    public Task<List<TourStartLocation>> GetTourStartLocationsAsync(List<Guid> tourIds) =>
        throw new NotSupportedException();

    public Task<List<DailyTourActivity>> GetDailyTourActivityAsync(DateOnly from, DateOnly to) =>
        throw new NotSupportedException();

    public Task<List<TourRunTimes>> GetTourRunTimesAsync(List<UserTour> userTours) =>
        throw new NotSupportedException();

    public Task<List<TourRunCounts>> SearchTourRunCountsAsync(string text, DateOnly from, DateOnly to) =>
        throw new NotSupportedException();

    public Task<List<CompletedTour>> GetCompletedToursAsync(Guid userId) => throw new NotSupportedException();

    public Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid userId, DateTime from, DateTime to) =>
        throw new NotSupportedException();
}

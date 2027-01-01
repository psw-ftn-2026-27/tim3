using Administration.Tests.Integration.Seeds;
using Exploration.Contracts;

namespace Administration.Tests.Integration;

// Stands in for Exploration at the contract boundary, like FakePaymentApi for Payment. Mirrors the
// real contract's semantics: every given pair is returned, without times when the tour was never started,
// and a tour not started in the period is returned with zeros.
public sealed class FakeExplorationApi : IExplorationApi
{
    public Task<List<TourRunTimes>> GetTourRunTimesAsync(List<UserTour> userTours)
    {
        var times = userTours
            .Select(userTour => TourRunTimesStubSeed.All.SingleOrDefault(times =>
                    times.UserId == userTour.UserId && times.TourId == userTour.TourId)
                ?? new TourRunTimes(userTour.UserId, userTour.TourId, null, null, null))
            .ToList();
        return Task.FromResult(times);
    }

    public Task<List<TourRunCounts>> SearchTourRunCountsAsync(string text, DateOnly from, DateOnly to)
    {
        var tours = TourPerformanceStubSeed.All
            .Select(tour => tour.Runs)
            .Where(runs => runs.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Select(runs => TourPerformanceStubSeed.IsPeriod(from, to)
                ? runs
                : runs with { StartedUsers = 0, CompletedUsers = 0 })
            .ToList();
        return Task.FromResult(tours);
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

    public Task<List<CompletedTour>> GetCompletedToursAsync(Guid userId)
    {
        return Task.FromResult(new List<CompletedTour>());
    }

    public Task<List<TourCompletion>> GetAllTourCompletionsAsync() => throw new NotSupportedException();

    public Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid userId, DateTime from, DateTime to) =>
        throw new NotSupportedException();
}

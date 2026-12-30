using Exploration.Tests.Integration.Seeds;
using Recommendations.Contracts;

namespace Exploration.Tests.Integration;

// Stands in for Recommendations at the contract boundary, so Exploration's tests need no Neo4j and
// control what the candidates are. Remembers the dismissals it received, because their consequence is
// in the other module.
public sealed class FakeRecommendationsApi : IRecommendationsApi
{
    public List<(Guid UserId, Guid TourId)> Dismissals { get; } = [];

    public Task<TourCandidateLookup> GetTourCandidatesAsync(Guid userId, Guid completedTourId)
    {
        var seeded = TourCandidateStubSeed.Candidates.FirstOrDefault(entry => entry.UserId == userId);
        return Task.FromResult(seeded.Lookup ?? TourCandidateLookup.Available([], [], []));
    }

    public Task<TourPathLookup> GetTourPathsAsync(Guid tourId)
    {
        var seeded = TourCandidateStubSeed.Paths.FirstOrDefault(entry => entry.TourId == tourId);
        return Task.FromResult(seeded.Lookup ?? TourPathLookup.Available([]));
    }

    public Task DismissTourAsync(Guid userId, Guid tourId)
    {
        Dismissals.Add((userId, tourId));
        return Task.CompletedTask;
    }

    // Exploration asks nothing about people or their settings and never requests a refresh.
    public Task<UserCandidateLookup> GetUserCandidatesAsync(Guid userId) => throw new NotSupportedException();

    public Task<UserConnectionLookup> GetUserConnectionAsync(Guid userId, Guid otherUserId) =>
        throw new NotSupportedException();

    public Task DismissUserAsync(Guid userId, Guid dismissedUserId) => throw new NotSupportedException();

    public Task<UserRecommendationSettings> GetSettingsAsync(Guid userId) => throw new NotSupportedException();

    public Task OptOutAsync(Guid userId) => throw new NotSupportedException();

    public Task OptInAsync(Guid userId) => throw new NotSupportedException();

    public void RequestRefresh() => throw new NotSupportedException();
}

using Recommendations.Contracts;
using Social.Tests.Integration.Seeds;

namespace Social.Tests.Integration;

// Stands in for Recommendations at the contract boundary, so Social's tests need no Neo4j and
// control who the candidates and connections are. Remembers the commands it received, because their
// consequence is in the other module. One instance serves all tests, so they compare with values read in Arrange.
public sealed class FakeRecommendationsApi : IRecommendationsApi
{
    public List<(Guid UserId, Guid DismissedUserId)> Dismissals { get; } = [];
    public List<Guid> OptOuts { get; } = [];
    public List<Guid> OptIns { get; } = [];
    public int RefreshRequestCount { get; private set; }

    public Task<UserCandidateLookup> GetUserCandidatesAsync(Guid userId)
    {
        var seeded = UserCandidateStubSeed.All.FirstOrDefault(entry => entry.UserId == userId);
        return Task.FromResult(seeded.Lookup ?? UserCandidateLookup.Available([]));
    }

    public Task<UserConnectionLookup> GetUserConnectionAsync(Guid userId, Guid otherUserId)
    {
        var seeded = UserConnectionStubSeed.All.FirstOrDefault(
            entry => entry.UserId == userId && entry.OtherUserId == otherUserId);
        return Task.FromResult(seeded.Lookup ?? UserConnectionLookup.None());
    }

    public Task DismissUserAsync(Guid userId, Guid dismissedUserId)
    {
        Dismissals.Add((userId, dismissedUserId));
        return Task.CompletedTask;
    }

    public Task<UserRecommendationSettings> GetSettingsAsync(Guid userId)
    {
        return Task.FromResult(new UserRecommendationSettings(false));
    }

    public Task OptOutAsync(Guid userId)
    {
        OptOuts.Add(userId);
        return Task.CompletedTask;
    }

    public Task OptInAsync(Guid userId)
    {
        OptIns.Add(userId);
        return Task.CompletedTask;
    }

    // Social asks nothing about tours.
    public Task<TourCandidateLookup> GetTourCandidatesAsync(Guid userId, Guid completedTourId) =>
        throw new NotSupportedException();

    public Task<TourPathLookup> GetTourPathsAsync(Guid tourId) => throw new NotSupportedException();

    public Task DismissTourAsync(Guid userId, Guid tourId) => throw new NotSupportedException();

    public void RequestRefresh()
    {
        RefreshRequestCount++;
    }
}

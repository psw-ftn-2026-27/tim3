using Recommendations.Tests.Integration.Seeds;
using Social.Contracts;

namespace Recommendations.Tests.Integration;

// Stands in for Social at the contract boundary, so the tests control every follow and membership
// without seeding another module's database.
public sealed class FakeSocialApi : ISocialApi
{
    public Task<List<UserFollow>> GetAllFollowsAsync()
    {
        return Task.FromResult(LinkStubSeed.Follows.ToList());
    }

    public Task<List<UserClubMembership>> GetAllClubMembershipsAsync()
    {
        return Task.FromResult(LinkStubSeed.Memberships.ToList());
    }

    // Recommendations reads neither club activity nor the clubs of one user.
    public Task<List<ActiveClubCount>> GetActiveClubCountsAsync(List<DateRange> ranges)
    {
        return Task.FromResult(new List<ActiveClubCount>());
    }

    public Task<List<UserClub>> GetClubsOfUserAsync(Guid userId)
    {
        return Task.FromResult(new List<UserClub>());
    }

    // Recommendations does not read club names.
    public Task<List<ClubName>> GetClubNamesAsync(List<Guid> clubIds)
    {
        return Task.FromResult(new List<ClubName>());
    }
}

using Games.Tests.Integration.Seeds;
using Social.Contracts;

namespace Games.Tests.Integration;

// Stands in for Social at the contract boundary, so the tests control the explorers' clubs without
// seeding another module's database.
public sealed class FakeSocialApi : ISocialApi
{
    public Task<List<UserClub>> GetClubsOfUserAsync(Guid userId)
    {
        return Task.FromResult(ClubStubSeed.All.Where(club => club.MemberIds.Contains(userId)).ToList());
    }

    // Games reads neither club activity nor the links between users.
    public Task<List<ActiveClubCount>> GetActiveClubCountsAsync(List<DateRange> ranges)
    {
        return Task.FromResult(new List<ActiveClubCount>());
    }

    public Task<List<UserFollow>> GetAllFollowsAsync()
    {
        return Task.FromResult(new List<UserFollow>());
    }

    public Task<List<UserClubMembership>> GetAllClubMembershipsAsync()
    {
        return Task.FromResult(new List<UserClubMembership>());
    }

    // Games does not read club names.
    public Task<List<ClubName>> GetClubNamesAsync(List<Guid> clubIds)
    {
        return Task.FromResult(new List<ClubName>());
    }
}

using Administration.Tests.Integration.Seeds;
using Social.Contracts;

namespace Administration.Tests.Integration;

// Stands in for Social at the contract boundary, like FakePaymentApi for Payment. Mirrors the real
// contract's semantics: both dates are included, and a club counts once in each range.
public sealed class FakeSocialApi : ISocialApi
{
    public Task<List<ActiveClubCount>> GetActiveClubCountsAsync(List<DateRange> ranges)
    {
        var counts = ranges
            .Select(range => new ActiveClubCount(range, CountActiveClubs(range)))
            .ToList();
        return Task.FromResult(counts);
    }

    // Administration does not read a user's clubs, so the stub has nothing to return here.
    public Task<List<UserClub>> GetClubsOfUserAsync(Guid userId)
    {
        return Task.FromResult(new List<UserClub>());
    }

    // Administration does not read the links between users either.
    public Task<List<UserFollow>> GetAllFollowsAsync()
    {
        return Task.FromResult(new List<UserFollow>());
    }

    public Task<List<UserClubMembership>> GetAllClubMembershipsAsync()
    {
        return Task.FromResult(new List<UserClubMembership>());
    }

    // Administration does not read club names.
    public Task<List<ClubName>> GetClubNamesAsync(List<Guid> clubIds)
    {
        return Task.FromResult(new List<ClubName>());
    }

    private static int CountActiveClubs(DateRange range)
    {
        return ClubOutingStubSeed.All
            .Where(outing => outing.Date >= range.From && outing.Date <= range.To)
            .Select(outing => outing.Club)
            .Distinct()
            .Count();
    }
}

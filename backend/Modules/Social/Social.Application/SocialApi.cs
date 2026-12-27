using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Contracts;

namespace Social.Application;

public sealed class SocialApi : ISocialApi
{
    private readonly IChronicleEntryReadRepository _chronicleEntryReadRepository;
    private readonly IClubReadRepository _clubReadRepository;

    public SocialApi(
        IChronicleEntryReadRepository chronicleEntryReadRepository,
        IClubReadRepository clubReadRepository)
    {
        _chronicleEntryReadRepository = chronicleEntryReadRepository;
        _clubReadRepository = clubReadRepository;
    }

    public async Task<List<ActiveClubCount>> GetActiveClubCountsAsync(List<DateRange> ranges)
    {
        if (ranges.Count == 0)
        {
            return [];
        }

        // One read covers all the ranges, so a chart with many parts does not ask the database for each.
        var outings = await _chronicleEntryReadRepository.GetOutingsAsync(
            ranges.Min(range => range.From), ranges.Max(range => range.To));

        return ranges.Select(range => new ActiveClubCount(range, CountActiveClubs(outings, range))).ToList();
    }

    public async Task<List<UserClub>> GetClubsOfUserAsync(Guid userId)
    {
        var clubs = await _clubReadRepository.GetClubsOfMemberAsync(userId);
        return clubs
            .Select(club => new UserClub(club.ClubId, club.Name, club.MemberIds))
            .ToList();
    }

    private static int CountActiveClubs(List<ClubOutingDto> outings, DateRange range)
    {
        return outings
            .Where(outing => outing.OutingDate >= range.From && outing.OutingDate <= range.To)
            .Select(outing => outing.ClubId)
            .Distinct()
            .Count();
    }
}

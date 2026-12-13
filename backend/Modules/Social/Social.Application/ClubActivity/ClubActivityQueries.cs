using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Domain.ChronicleEntries;

namespace Social.Application.ClubActivity;

public sealed class ClubActivityQueries
{
    private readonly IClubRepository _clubRepository;
    private readonly IChronicleEntryRepository _chronicleEntryRepository;
    private readonly IIdentityApi _identityApi;

    public ClubActivityQueries(
        IClubRepository clubRepository,
        IChronicleEntryRepository chronicleEntryRepository,
        IIdentityApi identityApi)
    {
        _clubRepository = clubRepository;
        _chronicleEntryRepository = chronicleEntryRepository;
        _identityApi = identityApi;
    }

    // The report is derived from the club's current members and its whole chronicle, so it is
    // computed by the domain service and never stored.
    public async Task<ClubActivityDto> GetClubActivityAsync(Guid clubId)
    {
        // An empty report would hide that the club does not exist.
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }

        var entries = await _chronicleEntryRepository.GetAllOfClubAsync(clubId);
        var report = ClubActivityAnalysis.Analyze(club, entries, ChronicleEntryDetails.TodayInSerbia());
        var names = await GetDisplayNamesAsync(report.MostActiveMembers.Select(member => member.UserId).ToList());

        return new ClubActivityDto(
            report.TotalOutings,
            report.OutingsInLastThreeMonths,
            report.AverageParticipants,
            report.MostActiveMembers
                .Select(member => new ActiveMemberDto(member.UserId, names.GetValueOrDefault(member.UserId, ""), member.Participations))
                .ToList(),
            report.BusiestMonth,
            report.Rating);
    }

    private async Task<Dictionary<Guid, string>> GetDisplayNamesAsync(List<Guid> userIds)
    {
        var names = await _identityApi.GetDisplayNamesAsync(userIds);
        return names.ToDictionary(name => name.UserId, name => name.DisplayName);
    }
}

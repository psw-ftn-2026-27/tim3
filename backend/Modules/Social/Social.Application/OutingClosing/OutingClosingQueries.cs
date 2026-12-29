using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Application.OutingParticipations;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Social.Domain.OutingParticipations;
using Social.Domain.Outings;

namespace Social.Application.OutingClosing;

public sealed class OutingClosingQueries
{
    private readonly IClubRepository _clubRepository;
    private readonly IOutingRepository _outingRepository;
    private readonly IOutingParticipationRepository _participationRepository;
    private readonly IChronicleEntryRepository _chronicleEntryRepository;
    private readonly IOutingReadRepository _outingReadRepository;
    private readonly IIdentityApi _identityApi;

    public OutingClosingQueries(
        IClubRepository clubRepository,
        IOutingRepository outingRepository,
        IOutingParticipationRepository participationRepository,
        IChronicleEntryRepository chronicleEntryRepository,
        IOutingReadRepository outingReadRepository,
        IIdentityApi identityApi)
    {
        _clubRepository = clubRepository;
        _outingRepository = outingRepository;
        _participationRepository = participationRepository;
        _chronicleEntryRepository = chronicleEntryRepository;
        _outingReadRepository = outingReadRepository;
        _identityApi = identityApi;
    }

    // Who may see the statistics is answered by OutingWrapUp and the statistics by OutingAnalysis, so
    // the rules are not repeated in SQL; only the text of the hardest puzzle and the names are read.
    public async Task<OutingWrapUpDto> GetWrapUpAsync(Guid userId, Guid clubId, Guid outingId)
    {
        var club = await GetClubAsync(clubId);
        var outing = await GetOutingAsync(clubId, outingId);
        OutingWrapUp.EnsureCanBeSeenBy(club, outing, userId, ChronicleEntryDetails.TodayInSerbia());

        var participations = await _participationRepository.GetAllOfOutingAsync(outingId);
        var existingEntry = await _chronicleEntryRepository.GetOfOutingAsync(outingId);
        var report = OutingAnalysis.Analyze(club, outing, participations);
        var names = await GetDisplayNamesAsync(club.Members.Select(member => member.UserId).ToList());

        return new OutingWrapUpDto(
            outing.Id,
            outing.Details.Title,
            outing.Details.DepartureDate,
            outing.Details.Destination,
            outing.Parcels.Count,
            await ToStatisticsAsync(outingId, report, names),
            club.Members
                .Select(member => new WrapUpMemberDto(member.UserId, names.GetValueOrDefault(member.UserId, ""),
                    report.ParticipantIds.Contains(member.UserId)))
                .ToList(),
            existingEntry is not null);
    }

    // The club page is open to everyone, so a user without the right to wrap up gets an empty list
    // instead of a rejection. The repository narrows the choice to past outings without an entry, and
    // OutingWrapUp still decides which of them await the wrap-up.
    public async Task<List<AwaitingOutingDto>> GetAwaitingOutingsAsync(Guid userId, Guid clubId)
    {
        var club = await GetClubAsync(clubId);
        if (!club.IsOwnerOrModerator(userId))
        {
            return [];
        }

        var today = ChronicleEntryDetails.TodayInSerbia();
        var pastOutings = await _outingRepository.GetOfClubDepartedBeforeWithoutEntryAsync(clubId, today);
        return pastOutings
            .Where(outing => OutingWrapUp.AwaitsWrapUp(outing, null, today))
            .OrderByDescending(outing => outing.Details.DepartureDate)
            .Select(outing => new AwaitingOutingDto(outing.Id, outing.Details.Title, outing.Details.DepartureDate))
            .ToList();
    }

    private async Task<OutingStatisticsDto> ToStatisticsAsync(Guid outingId, OutingReport report,
        Dictionary<Guid, string> names)
    {
        return new OutingStatisticsDto(
            report.ParticipantCount,
            report.ParticipationShare,
            report.SolvedAllCount,
            report.AverageSolved,
            await ToDtoAsync(outingId, report.HardestPuzzle),
            report.TopSolvers
                .Select(solver => new TopSolverDto(solver.MemberId, names.GetValueOrDefault(solver.MemberId, ""),
                    solver.Solved, solver.WrongAttempts))
                .ToList());
    }

    private async Task<HardestPuzzleDto?> ToDtoAsync(Guid outingId, HardestPuzzle? hardestPuzzle)
    {
        if (hardestPuzzle is null)
        {
            return null;
        }

        var contents = await _outingReadRepository.GetPuzzleContentsAsync(outingId, [hardestPuzzle.Day]);
        return new HardestPuzzleDto(hardestPuzzle.Day, contents.FirstOrDefault()?.Text ?? "", hardestPuzzle.SolvedShare,
            hardestPuzzle.WrongAttemptsPerAttempter);
    }

    private async Task<Club> GetClubAsync(Guid clubId)
    {
        // An empty answer would hide that the club does not exist.
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }

    private async Task<Outing> GetOutingAsync(Guid clubId, Guid outingId)
    {
        var outing = await _outingRepository.GetInClubAsync(clubId, outingId);
        if (outing is null)
        {
            throw new NotFoundException($"Outing {outingId} does not exist.");
        }
        return outing;
    }

    private async Task<Dictionary<Guid, string>> GetDisplayNamesAsync(List<Guid> userIds)
    {
        var names = await _identityApi.GetDisplayNamesAsync(userIds);
        return names.ToDictionary(name => name.UserId, name => name.DisplayName);
    }
}

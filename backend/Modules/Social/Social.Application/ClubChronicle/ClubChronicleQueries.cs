using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;

namespace Social.Application.ClubChronicle;

public sealed class ClubChronicleQueries
{
    private readonly IChronicleEntryReadRepository _chronicleEntryReadRepository;
    private readonly IClubReadRepository _clubReadRepository;
    private readonly IIdentityApi _identityApi;

    public ClubChronicleQueries(
        IChronicleEntryReadRepository chronicleEntryReadRepository,
        IClubReadRepository clubReadRepository,
        IIdentityApi identityApi)
    {
        _chronicleEntryReadRepository = chronicleEntryReadRepository;
        _clubReadRepository = clubReadRepository;
        _identityApi = identityApi;
    }

    // Without a kind the chronicle shows every entry. The filter is applied before paging, so the
    // total count and the pages hold only entries of the chosen kind.
    public async Task<PageResult<ChronicleEntryDto>> GetChronicleAsync(Guid clubId, ChronicleFilterDto filter, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        // An empty page would hide that the club does not exist.
        if (!await _clubReadRepository.ExistsAsync(clubId))
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }

        var rows = await _chronicleEntryReadRepository.GetPageOfClubAsync(clubId, filter.Kind, page, pageSize);
        var names = await GetDisplayNamesAsync(rows.Items.SelectMany(row => row.ParticipantIds).Distinct().ToList());

        return new PageResult<ChronicleEntryDto>(rows.Items.Select(row => ToDto(row, names)).ToList(), rows.TotalCount);
    }

    public async Task<ChronicleEntryDto> GetEntryAsync(Guid clubId, Guid entryId)
    {
        var row = await _chronicleEntryReadRepository.GetInClubAsync(clubId, entryId);
        if (row is null)
        {
            throw new NotFoundException($"Chronicle entry {entryId} does not exist.");
        }

        var names = await GetDisplayNamesAsync(row.ParticipantIds);
        return ToDto(row, names);
    }

    private static ChronicleEntryDto ToDto(ChronicleEntryRowDto row, Dictionary<Guid, string> names)
    {
        return new ChronicleEntryDto(
            row.Id,
            row.ClubId,
            row.AuthorId,
            row.Title,
            row.OutingDate,
            row.Place,
            row.Description,
            row.Images,
            row.ParticipantIds
                .Select(participantId => new ClubUserDto(participantId, names.GetValueOrDefault(participantId, "")))
                .ToList(),
            row.Kind,
            row.Placement);
    }

    private async Task<Dictionary<Guid, string>> GetDisplayNamesAsync(List<Guid> userIds)
    {
        var names = await _identityApi.GetDisplayNamesAsync(userIds);
        return names.ToDictionary(name => name.UserId, name => name.DisplayName);
    }
}

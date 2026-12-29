using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Application.Profiles;

namespace Social.Application.ClubChronicle;

public sealed class ClubChronicleQueries
{
    private readonly IChronicleEntryReadRepository _chronicleEntryReadRepository;
    private readonly IClubReadRepository _clubReadRepository;
    private readonly IProfileReadRepository _profileReadRepository;
    private readonly IIdentityApi _identityApi;

    public ClubChronicleQueries(
        IChronicleEntryReadRepository chronicleEntryReadRepository,
        IClubReadRepository clubReadRepository,
        IProfileReadRepository profileReadRepository,
        IIdentityApi identityApi)
    {
        _chronicleEntryReadRepository = chronicleEntryReadRepository;
        _clubReadRepository = clubReadRepository;
        _profileReadRepository = profileReadRepository;
        _identityApi = identityApi;
    }

    // Without a filter the chronicle shows every entry. The filter is applied before paging, so the
    // total count and the pages hold only the entries it lets through. Text of only spaces filters nothing.
    public async Task<PageResult<ChronicleEntryDto>> GetChronicleAsync(Guid clubId, ChronicleFilterDto filter, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        await EnsureClubExistsAsync(clubId);

        var text = string.IsNullOrWhiteSpace(filter.Text) ? null : filter.Text.Trim();
        var rows = await _chronicleEntryReadRepository.GetPageOfClubAsync(clubId, filter with { Text = text }, page, pageSize);
        var users = await GetUsersAsync(rows.Items.SelectMany(row => row.ParticipantIds).Distinct().ToList());

        return new PageResult<ChronicleEntryDto>(rows.Items.Select(row => ToDto(row, users)).ToList(), rows.TotalCount);
    }

    // The months the newspaper of the club can be leafed through, from the newest.
    public async Task<List<ChronicleMonthDto>> GetMonthsAsync(Guid clubId)
    {
        await EnsureClubExistsAsync(clubId);

        return await _chronicleEntryReadRepository.GetMonthsOfClubAsync(clubId);
    }

    public async Task<ChronicleEntryDto> GetEntryAsync(Guid clubId, Guid entryId)
    {
        var row = await _chronicleEntryReadRepository.GetInClubAsync(clubId, entryId);
        if (row is null)
        {
            throw new NotFoundException($"Chronicle entry {entryId} does not exist.");
        }

        var users = await GetUsersAsync(row.ParticipantIds);
        return ToDto(row, users);
    }

    private static ChronicleEntryDto ToDto(ChronicleEntryRowDto row, Dictionary<Guid, ClubUserDto> users)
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
            row.ParticipantIds.Select(participantId => users[participantId]).ToList(),
            row.Kind,
            row.Placement,
            row.IsFromAdventCalendar);
    }

    private async Task EnsureClubExistsAsync(Guid clubId)
    {
        // An empty answer would hide that the club does not exist.
        if (!await _clubReadRepository.ExistsAsync(clubId))
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
    }

    // The name comes from Identity and the avatar from the user's profile in this module.
    private async Task<Dictionary<Guid, ClubUserDto>> GetUsersAsync(List<Guid> userIds)
    {
        var names = (await _identityApi.GetDisplayNamesAsync(userIds))
            .ToDictionary(name => name.UserId, name => name.DisplayName);
        var avatars = await _profileReadRepository.GetAvatarUrlsAsync(userIds);
        return userIds.Distinct().ToDictionary(userId => userId,
            userId => new ClubUserDto(userId, names.GetValueOrDefault(userId, ""), avatars.GetValueOrDefault(userId)));
    }
}

using Shared.Domain;
using Social.Application.ClubChronicle;

namespace Social.Application.ChronicleEntries;

public interface IChronicleEntryReadRepository
{
    Task<PageResult<ChronicleEntryRowDto>> GetPageOfClubAsync(Guid clubId, ChronicleFilterDto filter, int page, int pageSize);
    Task<List<ChronicleMonthDto>> GetMonthsOfClubAsync(Guid clubId);
    Task<ChronicleEntryRowDto?> GetInClubAsync(Guid clubId, Guid entryId);
    Task<List<ClubOutingDto>> GetOutingsAsync(DateOnly from, DateOnly to);
}

using Shared.Domain;
using Social.Application.ClubChronicle;
using Social.Domain.ChronicleEntries;

namespace Social.Application.ChronicleEntries;

public interface IChronicleEntryReadRepository
{
    Task<PageResult<ChronicleEntryRowDto>> GetPageOfClubAsync(Guid clubId, EntryKind? kind, int page, int pageSize);
    Task<ChronicleEntryRowDto?> GetInClubAsync(Guid clubId, Guid entryId);
    Task<List<ClubOutingDto>> GetOutingsAsync(DateOnly from, DateOnly to);
}

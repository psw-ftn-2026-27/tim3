using Shared.Domain;
using Social.Application.ClubChronicle;

namespace Social.Application.ChronicleEntries;

public interface IChronicleEntryReadRepository
{
    Task<PageResult<ChronicleEntryRowDto>> GetPageOfClubAsync(Guid clubId, int page, int pageSize);
    Task<ChronicleEntryRowDto?> GetInClubAsync(Guid clubId, Guid entryId);
}

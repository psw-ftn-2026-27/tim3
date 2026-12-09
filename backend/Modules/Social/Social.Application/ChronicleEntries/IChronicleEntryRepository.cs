using Social.Domain.ChronicleEntries;

namespace Social.Application.ChronicleEntries;

public interface IChronicleEntryRepository
{
    Task<ChronicleEntry?> GetInClubAsync(Guid clubId, Guid entryId);
    Task<List<ChronicleEntry>> GetAllOfClubAsync(Guid clubId);
    void Add(ChronicleEntry entry);
    void Remove(ChronicleEntry entry);
}

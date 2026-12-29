using Social.Domain.ChronicleEntries;

namespace Social.Application.ChronicleEntries;

public interface IChronicleEntryRepository
{
    Task<ChronicleEntry?> GetInClubAsync(Guid clubId, Guid entryId);
    Task<List<ChronicleEntry>> GetAllOfClubAsync(Guid clubId);
    // The entry recorded from the outing's wrap-up, if there is one.
    Task<ChronicleEntry?> GetOfOutingAsync(Guid outingId);
    void Add(ChronicleEntry entry);
    void Remove(ChronicleEntry entry);
}

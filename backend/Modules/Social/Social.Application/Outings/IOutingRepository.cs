using Social.Domain.Outings;

namespace Social.Application.Outings;

public interface IOutingRepository
{
    Task<Outing?> GetInClubAsync(Guid clubId, Guid outingId);
    // Every outing of the club departing on the given day or later, cancelled ones included.
    Task<List<Outing>> GetOfClubDepartingFromAsync(Guid clubId, DateOnly from);
    // Every outing of the club departing before the given day from which no chronicle entry was recorded,
    // cancelled ones included.
    Task<List<Outing>> GetOfClubDepartedBeforeWithoutEntryAsync(Guid clubId, DateOnly before);
    void Add(Outing outing);
}

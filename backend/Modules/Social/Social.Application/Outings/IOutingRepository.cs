using Social.Domain.Outings;

namespace Social.Application.Outings;

public interface IOutingRepository
{
    Task<Outing?> GetInClubAsync(Guid clubId, Guid outingId);
    // Every outing of the club departing on the given day or later, cancelled ones included.
    Task<List<Outing>> GetOfClubDepartingFromAsync(Guid clubId, DateOnly from);
    void Add(Outing outing);
}

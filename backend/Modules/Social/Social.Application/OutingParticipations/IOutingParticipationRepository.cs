using Social.Domain.OutingParticipations;

namespace Social.Application.OutingParticipations;

public interface IOutingParticipationRepository
{
    Task<OutingParticipation?> GetAsync(Guid outingId, Guid memberId);
    Task<List<OutingParticipation>> GetAllOfOutingAsync(Guid outingId);
    void Add(OutingParticipation participation);
}

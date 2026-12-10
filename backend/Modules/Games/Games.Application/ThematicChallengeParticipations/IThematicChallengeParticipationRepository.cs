using Games.Domain.ThematicChallengeParticipations;

namespace Games.Application.ThematicChallengeParticipations;

public interface IThematicChallengeParticipationRepository
{
    Task<ThematicChallengeParticipation?> GetAsync(Guid explorerId, Guid thematicChallengeId);
    Task<List<ThematicChallengeParticipation>> GetByExplorerAsync(Guid explorerId);
    void Add(ThematicChallengeParticipation participation);
}

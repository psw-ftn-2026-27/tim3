using Games.Domain.ThematicChallengeParticipations;

namespace Games.Application.ThematicChallengeParticipations;

public interface IThematicChallengeParticipationRepository
{
    Task<ThematicChallengeParticipation?> GetAsync(Guid explorerId, Guid thematicChallengeId);
    void Add(ThematicChallengeParticipation participation);
}

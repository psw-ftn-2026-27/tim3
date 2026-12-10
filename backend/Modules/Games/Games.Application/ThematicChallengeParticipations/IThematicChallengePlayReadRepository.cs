using Games.Application.ThematicChallengeSolving;

namespace Games.Application.ThematicChallengeParticipations;

public interface IThematicChallengePlayReadRepository
{
    Task<ThematicChallengePlayDto?> GetByIdAsync(Guid explorerId, Guid thematicChallengeId, DateTime now);
}

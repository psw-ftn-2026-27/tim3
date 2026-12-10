using Games.Application.ThematicChallengeSolving;
using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeParticipations;

public interface IThematicChallengeParticipationReadRepository
{
    Task<CurrentThematicChallengeToSolveDto?> GetCurrentAsync(Guid explorerId, ThematicChallengeKind kind, DateTime now);
    Task<ThematicChallengePlayDto?> GetByIdAsync(Guid explorerId, Guid thematicChallengeId, DateTime now);
    Task<int> GetExperienceSumAsync(Guid explorerId);
}

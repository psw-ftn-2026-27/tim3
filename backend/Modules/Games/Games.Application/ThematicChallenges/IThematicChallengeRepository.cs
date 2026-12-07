using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallenges;

public interface IThematicChallengeRepository
{
    Task<ThematicChallenge?> GetByIdAsync(Guid id);
    void Add(ThematicChallenge thematicChallenge);
    void Remove(ThematicChallenge thematicChallenge);
}

using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallenges;

public interface IThematicChallengeRepository
{
    Task<ThematicChallenge?> GetByIdAsync(Guid id);
    Task<ThematicChallenge?> GetLastPublishedAsync(ThematicChallengeKind kind);
    void Add(ThematicChallenge thematicChallenge);
    void Remove(ThematicChallenge thematicChallenge);
}

using Games.Domain.LocationChallenges;

namespace Games.Application.LocationChallenges;

public interface ILocationChallengeRepository
{
    Task<LocationChallenge?> GetByIdAsync(Guid id);
    Task<List<LocationChallenge>> GetByThematicChallengeAsync(Guid thematicChallengeId);
    void Add(LocationChallenge locationChallenge);
    void Remove(LocationChallenge locationChallenge);
}

using Games.Domain.LocationChallenges;

namespace Games.Application.LocationChallenges;

public interface ILocationChallengeRepository
{
    Task<LocationChallenge?> GetByIdAsync(Guid id);
    Task<List<LocationChallenge>> GetByThematicChallengeAsync(Guid thematicChallengeId);
    Task<List<LocationChallenge>> GetByCompetitionAsync(Guid competitionId);
    void Add(LocationChallenge locationChallenge);
    void Remove(LocationChallenge locationChallenge);
}

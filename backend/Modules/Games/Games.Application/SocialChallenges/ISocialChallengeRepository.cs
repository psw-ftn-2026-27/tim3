using Games.Domain.SocialChallenges;

namespace Games.Application.SocialChallenges;

public interface ISocialChallengeRepository
{
    Task<SocialChallenge?> GetByIdAsync(Guid id);
    Task<List<SocialChallenge>> GetByThematicChallengeAsync(Guid thematicChallengeId);
    Task<List<SocialChallenge>> GetByCompetitionAsync(Guid competitionId);
    void Add(SocialChallenge socialChallenge);
    void Remove(SocialChallenge socialChallenge);
}

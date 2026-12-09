using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ThematicChallengeParticipations;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ThematicChallengeParticipations;

internal sealed class ThematicChallengeParticipationRepository : IThematicChallengeParticipationRepository
{
    private readonly GamesDbContext _dbContext;

    public ThematicChallengeParticipationRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ThematicChallengeParticipation?> GetAsync(Guid explorerId, Guid thematicChallengeId)
    {
        return _dbContext.ThematicChallengeParticipations.FirstOrDefaultAsync(participation =>
            participation.ExplorerId == explorerId && participation.ThematicChallengeId == thematicChallengeId);
    }

    public void Add(ThematicChallengeParticipation participation)
    {
        _dbContext.ThematicChallengeParticipations.Add(participation);
    }
}

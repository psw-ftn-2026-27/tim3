using Games.Application.ThematicChallengeParticipations;
using Games.Application.ThematicChallengeSolving;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ThematicChallengeParticipations;

internal sealed class ThematicChallengeParticipationReadRepository : IThematicChallengeParticipationReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ThematicChallengeParticipationReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The bonuses of every thematic challenge the explorer solved.
    public Task<int> GetExperienceSumAsync(Guid explorerId)
    {
        return _dbContext.ThematicChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId)
            .SumAsync(participation => participation.ExperienceGained ?? 0);
    }

    // Two thematic challenges of the same kind are never current at once, so only the last published one can be.
    // Its deadline and whether it has expired are asked of the same rules ThematicChallenge uses.
    public async Task<CurrentThematicChallengeToSolveDto?> GetCurrentAsync(Guid explorerId, ThematicChallengeKind kind, DateTime now)
    {
        var placeKind = Place.PlaceKindFor(kind);
        var lastPublished = await _dbContext.ThematicChallenges
            .Where(thematicChallenge => thematicChallenge.Place.Kind == placeKind && thematicChallenge.PublishedAt != null)
            .OrderByDescending(thematicChallenge => thematicChallenge.PublishedAt)
            .Select(thematicChallenge => new
            {
                thematicChallenge.Id,
                thematicChallenge.Name,
                thematicChallenge.Image,
                thematicChallenge.PublishedAt,
                IsSolved = _dbContext.ThematicChallengeParticipations.Any(participation =>
                    participation.ThematicChallengeId == thematicChallenge.Id
                    && participation.ExplorerId == explorerId
                    && participation.Status == ThematicChallengeParticipationStatus.Solved)
            })
            .FirstOrDefaultAsync();

        if (lastPublished is null || ThematicChallenge.IsExpiredFor(kind, lastPublished.PublishedAt, now))
        {
            return null;
        }
        return new CurrentThematicChallengeToSolveDto(lastPublished.Id, lastPublished.Name, lastPublished.Image,
            ThematicChallenge.DeadlineFor(kind, lastPublished.PublishedAt)!.Value, lastPublished.IsSolved);
    }
}

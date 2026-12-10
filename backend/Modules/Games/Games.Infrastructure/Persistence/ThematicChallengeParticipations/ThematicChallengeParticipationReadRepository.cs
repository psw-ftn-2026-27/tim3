using Games.Application.Quizzes;
using Games.Application.ThematicChallengeParticipations;
using Games.Application.ThematicChallenges;
using Games.Application.ThematicChallengeSolving;
using Games.Domain.SocialChallengeExecutions;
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

    // The thematic challenge with its chain, as the explorer solves it. The XP a solved challenge brought is read
    // from that challenge's own participation; for a social challenge, from the solved execution the explorer started.
    public async Task<ThematicChallengePlayDto?> GetByIdAsync(Guid explorerId, Guid thematicChallengeId, DateTime now)
    {
        var thematicChallenge = await _dbContext.ThematicChallenges
            .Where(thematicChallenge => thematicChallenge.Id == thematicChallengeId
                && thematicChallenge.Status == ThematicChallengeStatus.Published)
            .Select(thematicChallenge => new
            {
                thematicChallenge.Id,
                thematicChallenge.Name,
                PlaceKind = thematicChallenge.Place.Kind,
                PlaceName = thematicChallenge.Place.Name,
                thematicChallenge.ExperienceGained,
                thematicChallenge.PublishedAt
            })
            .FirstOrDefaultAsync();
        if (thematicChallenge is null)
        {
            return null;
        }
        var kind = Place.ChallengeKindFor(thematicChallenge.PlaceKind);
        if (ThematicChallenge.IsExpiredFor(kind, thematicChallenge.PublishedAt, now))
        {
            return null;
        }

        var participation = await GetParticipationAsync(explorerId, thematicChallengeId);
        var chainChallenges = await GetChainChallengesAsync(explorerId, thematicChallengeId);
        var chain = chainChallenges
            .Select(chainChallenge => ToChainChallengeToSolve(chainChallenge, participation))
            .ToList();
        var experienceEarned = chain
            .Where(chainChallenge => chainChallenge.State == ChainChallengeState.Solved)
            .Sum(chainChallenge => chainChallenge.ExperienceGained)
            + (participation?.ExperienceGained ?? 0);

        return new ThematicChallengePlayDto(thematicChallenge.Id, thematicChallenge.Name, thematicChallenge.PlaceKind,
            thematicChallenge.PlaceName, thematicChallenge.ExperienceGained,
            ThematicChallenge.DeadlineFor(kind, thematicChallenge.PublishedAt)!.Value,
            participation?.Status == ThematicChallengeParticipationStatus.Solved, experienceEarned, chain);
    }

    private async Task<ParticipationRow?> GetParticipationAsync(Guid explorerId, Guid thematicChallengeId)
    {
        var participation = await _dbContext.ThematicChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId
                && participation.ThematicChallengeId == thematicChallengeId)
            .Select(participation => new
            {
                participation.ActiveChallengeId,
                participation.SolvedChallengeIds,
                participation.Status,
                participation.ExperienceGained
            })
            .FirstOrDefaultAsync();
        if (participation is null)
        {
            return null;
        }
        return new ParticipationRow(participation.ActiveChallengeId, participation.SolvedChallengeIds.ToList(),
            participation.Status, participation.ExperienceGained);
    }

    // The chain in the same order as the administrator sees it: quizzes, social challenges, location challenges.
    private async Task<List<ChainChallengeRow>> GetChainChallengesAsync(Guid explorerId, Guid thematicChallengeId)
    {
        var quizzes = await _dbContext.Quizzes
            .Where(quiz => quiz.ThematicChallengeId == thematicChallengeId)
            .OrderBy(quiz => quiz.Details.Title)
            .ThenBy(quiz => quiz.Id)
            .Select(quiz => new ChainChallengeRow(quiz.Id, ChainChallengeType.Quiz, quiz.Details.Title,
                quiz.Details.ExperiencePoints, quiz.Details.Description,
                quiz.Location == null ? null : new LocationDto(quiz.Location.Latitude, quiz.Location.Longitude),
                _dbContext.QuizParticipations
                    .Where(participation => participation.QuizId == quiz.Id && participation.ExplorerId == explorerId)
                    .Select(participation => participation.ExperienceGained)
                    .FirstOrDefault()))
            .ToListAsync();
        var socialChallenges = await _dbContext.SocialChallenges
            .Where(socialChallenge => socialChallenge.ThematicChallengeId == thematicChallengeId)
            .OrderBy(socialChallenge => socialChallenge.Name)
            .ThenBy(socialChallenge => socialChallenge.Id)
            .Select(socialChallenge => new ChainChallengeRow(socialChallenge.Id, ChainChallengeType.SocialChallenge,
                socialChallenge.Name, socialChallenge.Completion.ExperienceGained, null,
                socialChallenge.Location == null
                    ? null
                    : new LocationDto(socialChallenge.Location.Latitude, socialChallenge.Location.Longitude),
                _dbContext.SocialChallengeExecutions
                    .Where(execution => execution.ChallengeId == socialChallenge.Id
                        && execution.StartedBy == explorerId
                        && execution.Status == SocialChallengeExecutionStatus.Solved)
                    .OrderByDescending(execution => execution.SolvedAt)
                    .Select(execution => execution.Participants
                        .Where(participant => participant.ExplorerId == explorerId)
                        .Select(participant => participant.ExperienceGained)
                        .FirstOrDefault())
                    .FirstOrDefault()))
            .ToListAsync();
        var locationChallenges = await _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.ThematicChallengeId == thematicChallengeId)
            .OrderBy(locationChallenge => locationChallenge.Name)
            .ThenBy(locationChallenge => locationChallenge.Id)
            .Select(locationChallenge => new ChainChallengeRow(locationChallenge.Id, ChainChallengeType.LocationChallenge,
                locationChallenge.Name, locationChallenge.ExperienceGained, null,
                new LocationDto(locationChallenge.StartLocation.Latitude, locationChallenge.StartLocation.Longitude),
                _dbContext.LocationChallengeParticipations
                    .Where(participation => participation.LocationChallengeId == locationChallenge.Id
                        && participation.ExplorerId == explorerId)
                    .Select(participation => participation.ExperienceGained)
                    .FirstOrDefault()))
            .ToListAsync();

        return [.. quizzes, .. socialChallenges, .. locationChallenges];
    }

    // P2: while one challenge is active, the other unsolved ones are locked.
    private static ChainChallengeToSolveDto ToChainChallengeToSolve(ChainChallengeRow chainChallenge, ParticipationRow? participation)
    {
        var state = StateOf(chainChallenge.Id, participation);
        var experienceGained = state == ChainChallengeState.Solved
            ? chainChallenge.ExperienceGainedByExplorer ?? 0
            : chainChallenge.ExperienceGained;

        return new ChainChallengeToSolveDto(chainChallenge.Id, chainChallenge.Type, chainChallenge.Name, experienceGained, state,
            chainChallenge.Description, chainChallenge.Location);
    }

    private static ChainChallengeState StateOf(Guid challengeId, ParticipationRow? participation)
    {
        if (participation is null)
        {
            return ChainChallengeState.Available;
        }
        if (participation.SolvedChallengeIds.Contains(challengeId))
        {
            return ChainChallengeState.Solved;
        }
        if (participation.ActiveChallengeId == challengeId)
        {
            return ChainChallengeState.Active;
        }
        return participation.ActiveChallengeId is null ? ChainChallengeState.Available : ChainChallengeState.Locked;
    }

    private sealed record ParticipationRow(Guid? ActiveChallengeId, List<Guid> SolvedChallengeIds,
        ThematicChallengeParticipationStatus Status, int? ExperienceGained);

    private sealed record ChainChallengeRow(Guid Id, ChainChallengeType Type, string Name, int ExperienceGained,
        string? Description, LocationDto? Location, int? ExperienceGainedByExplorer);
}

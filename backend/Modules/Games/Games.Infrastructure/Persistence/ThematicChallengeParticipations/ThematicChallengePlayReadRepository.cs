using Games.Application.Quizzes;
using Games.Application.ThematicChallengeParticipations;
using Games.Application.ThematicChallenges;
using Games.Application.ThematicChallengeSolving;
using Games.Domain.Chains;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ThematicChallengeParticipations;

// The circle of a thematic challenge as one explorer solves it: the chain's challenges from their own tables,
// with the state each has in the explorer's participation and the XP each brought.
internal sealed class ThematicChallengePlayReadRepository : IThematicChallengePlayReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ThematicChallengePlayReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The thematic challenge with its chain, as the explorer solves it. The XP a solved challenge brought is read
    // from that challenge's own participation; for a social challenge, from the solved execution the explorer started.
    public async Task<ThematicChallengePlayDto?> GetByIdAsync(Guid explorerId, Guid thematicChallengeId, DateTime now)
    {
        var thematicChallenge = await GetPublishedAsync(thematicChallengeId);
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
        var experienceEarned = ExperienceEarnedIn(chain, participation);

        return new ThematicChallengePlayDto(thematicChallenge.Id, thematicChallenge.Name, thematicChallenge.PlaceKind,
            thematicChallenge.PlaceName, thematicChallenge.ExperienceGained,
            ThematicChallenge.DeadlineFor(kind, thematicChallenge.PublishedAt)!.Value,
            participation?.Status == ThematicChallengeParticipationStatus.Solved, experienceEarned, chain);
    }

    private Task<ThematicChallengeRow?> GetPublishedAsync(Guid thematicChallengeId)
    {
        return _dbContext.ThematicChallenges
            .Where(thematicChallenge => thematicChallenge.Id == thematicChallengeId
                && thematicChallenge.Status == ThematicChallengeStatus.Published)
            .Select(thematicChallenge => new ThematicChallengeRow(thematicChallenge.Id, thematicChallenge.Name,
                thematicChallenge.Place.Kind, thematicChallenge.Place.Name, thematicChallenge.ExperienceGained,
                thematicChallenge.PublishedAt))
            .FirstOrDefaultAsync();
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
        var quizzes = await GetChainQuizzesAsync(explorerId, thematicChallengeId);
        var socialChallenges = await GetChainSocialChallengesAsync(explorerId, thematicChallengeId);
        var locationChallenges = await GetChainLocationChallengesAsync(explorerId, thematicChallengeId);

        return [.. quizzes, .. socialChallenges, .. locationChallenges];
    }

    // The XP a quiz brought is in the explorer's participation in it.
    private Task<List<ChainChallengeRow>> GetChainQuizzesAsync(Guid explorerId, Guid thematicChallengeId)
    {
        return _dbContext.Quizzes
            .Where(quiz => quiz.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && quiz.ChainMembership.ChainId == thematicChallengeId)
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
    }

    // The XP a social challenge brought is the explorer's share of the last solved execution they started.
    private Task<List<ChainChallengeRow>> GetChainSocialChallengesAsync(Guid explorerId, Guid thematicChallengeId)
    {
        return _dbContext.SocialChallenges
            .Where(socialChallenge => socialChallenge.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && socialChallenge.ChainMembership.ChainId == thematicChallengeId)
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
    }

    // The XP a location challenge brought is in the explorer's participation in it.
    private Task<List<ChainChallengeRow>> GetChainLocationChallengesAsync(Guid explorerId, Guid thematicChallengeId)
    {
        return _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && locationChallenge.ChainMembership.ChainId == thematicChallengeId)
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
    }

    // The XP of the solved challenges in the chain, plus the bonus once the thematic challenge is solved.
    private static int ExperienceEarnedIn(List<ChainChallengeToSolveDto> chain, ParticipationRow? participation)
    {
        return chain
            .Where(chainChallenge => chainChallenge.State == ChainChallengeState.Solved)
            .Sum(chainChallenge => chainChallenge.ExperienceGained)
            + (participation?.ExperienceGained ?? 0);
    }

    // P2: the state of each challenge is asked of the participation's rule; a solved one shows the XP it brought.
    private static ChainChallengeToSolveDto ToChainChallengeToSolve(ChainChallengeRow chainChallenge, ParticipationRow? participation)
    {
        var state = participation is null
            ? ChainChallengeState.Available
            : ThematicChallengeParticipation.StateOf(chainChallenge.Id, participation.ActiveChallengeId,
                participation.SolvedChallengeIds);
        var experienceGained = state == ChainChallengeState.Solved
            ? chainChallenge.ExperienceGainedByExplorer ?? 0
            : chainChallenge.ExperienceGained;

        return new ChainChallengeToSolveDto(chainChallenge.Id, chainChallenge.Type, chainChallenge.Name, experienceGained, state,
            chainChallenge.Description, chainChallenge.Location);
    }

    private sealed record ThematicChallengeRow(Guid Id, string Name, PlaceKind PlaceKind, string PlaceName,
        int ExperienceGained, DateTime? PublishedAt);

    private sealed record ParticipationRow(Guid? ActiveChallengeId, List<Guid> SolvedChallengeIds,
        ThematicChallengeParticipationStatus Status, int? ExperienceGained);

    private sealed record ChainChallengeRow(Guid Id, ChainChallengeType Type, string Name, int ExperienceGained,
        string? Description, LocationDto? Location, int? ExperienceGainedByExplorer);
}

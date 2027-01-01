using Games.Application.Races;
using Games.Application.SocialChallengeExecutions;
using Games.Application.SocialChallenges;
using Games.Domain.SocialChallengeExecutions;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.SocialChallengePlaying;

public sealed class SocialChallengePlayingQueries
{
    private readonly ISocialChallengeReadRepository _socialChallengeReadRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly ISocialChallengeExecutionRepository _executionRepository;
    private readonly RaceLoader _raceLoader;

    public SocialChallengePlayingQueries(
        ISocialChallengeReadRepository socialChallengeReadRepository,
        ISocialChallengeRepository socialChallengeRepository,
        ISocialChallengeExecutionRepository executionRepository,
        RaceLoader raceLoader)
    {
        _socialChallengeReadRepository = socialChallengeReadRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _executionRepository = executionRepository;
        _raceLoader = raceLoader;
    }

    // P8 of thematic challenge solving: a social challenge from a chain is listed only while its execution runs.
    // Whether an execution has expired is derived by the execution from the current time, so the active ones are
    // loaded as aggregates instead of repeating that derivation in SQL.
    public async Task<PageResult<PublishedSocialChallengeDto>> GetPublishedAsync(Guid explorerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var now = DateTime.UtcNow;
        var activeChainExecutions = await _executionRepository.GetActiveInThematicChallengesAsync();
        var runningChainChallengeIds = activeChainExecutions
            .Where(execution => !execution.IsExpired(now))
            .Select(execution => execution.ChallengeId)
            .ToList();

        return await _socialChallengeReadRepository.GetPublishedAsync(explorerId, runningChainChallengeIds, page, pageSize);
    }

    // Expiry and the active count are derived by the execution from the current time, so the
    // execution is loaded as an aggregate instead of repeating that derivation in SQL.
    // In a race it is the execution of the explorer's team, also before the explorer joins it.
    public async Task<SocialChallengeExecutionDto> GetExecutionAsync(Guid socialChallengeId, Guid explorerId, Guid? lobbyId)
    {
        var now = DateTime.UtcNow;
        var socialChallenge = await _socialChallengeRepository.GetByIdAsync(socialChallengeId);
        if (socialChallenge is null)
        {
            throw new NotFoundException($"Social challenge {socialChallengeId} does not exist.");
        }
        var execution = await GetLatestExecutionAsync(socialChallengeId, explorerId, lobbyId, now);
        if (execution is null)
        {
            throw new NotFoundException($"You have not activated social challenge {socialChallengeId}.");
        }

        var status = execution.IsExpired(now) ? SocialChallengeExecutionStatus.Expired : execution.Status;
        var participant = execution.Participants.SingleOrDefault(participant => participant.ExplorerId == explorerId);

        return new SocialChallengeExecutionDto(
            status,
            execution.ActiveCount(now),
            socialChallenge.Gathering.PeopleRequired,
            status == SocialChallengeExecutionStatus.Solved ? socialChallenge.Completion.EndMessage : null,
            participant?.ExperienceGained,
            socialChallenge.ChainMembership?.ThematicChallengeId);
    }

    private async Task<SocialChallengeExecution?> GetLatestExecutionAsync(Guid socialChallengeId, Guid explorerId, Guid? lobbyId,
        DateTime now)
    {
        if (lobbyId is null)
        {
            return await _executionRepository.GetLatestForExplorerAsync(socialChallengeId, explorerId);
        }

        var participant = await _raceLoader.ReadParticipantAsync(explorerId, lobbyId.Value, now);
        return await _executionRepository.GetLatestOfTeamAsync(socialChallengeId, participant.TeamId);
    }
}

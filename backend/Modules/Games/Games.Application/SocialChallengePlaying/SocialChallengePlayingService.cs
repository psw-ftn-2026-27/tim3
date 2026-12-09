using Games.Application.ExplorerExperiences;
using Games.Application.SocialChallengeExecutions;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Maps.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.SocialChallengePlaying;

public sealed class SocialChallengePlayingService
{
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly ISocialChallengeExecutionRepository _executionRepository;
    private readonly IMapsApi _mapsApi;
    private readonly SocialChallengePlay _socialChallengePlay;
    private readonly ExplorerExperienceLoader _explorerExperienceLoader;
    private readonly ThematicChallengeChainLoader _chainLoader;
    private readonly IUnitOfWork _unitOfWork;

    public SocialChallengePlayingService(
        ISocialChallengeRepository socialChallengeRepository,
        ISocialChallengeExecutionRepository executionRepository,
        IMapsApi mapsApi,
        SocialChallengePlay socialChallengePlay,
        ExplorerExperienceLoader explorerExperienceLoader,
        ThematicChallengeChainLoader chainLoader,
        IUnitOfWork unitOfWork)
    {
        _socialChallengeRepository = socialChallengeRepository;
        _executionRepository = executionRepository;
        _mapsApi = mapsApi;
        _socialChallengePlay = socialChallengePlay;
        _explorerExperienceLoader = explorerExperienceLoader;
        _chainLoader = chainLoader;
        _unitOfWork = unitOfWork;
    }

    public async Task ActivateAsync(Guid socialChallengeId, Guid explorerId)
    {
        var socialChallenge = await GetSocialChallengeAsync(socialChallengeId);
        var position = await GetPositionAsync(explorerId);
        var currentExecution = await _executionRepository.GetActiveAsync(socialChallengeId);
        var thematicChallenge = await _chainLoader.GetThematicChallengeAsync(socialChallenge.ThematicChallengeId);
        var existingThematicParticipation = await _chainLoader.GetParticipationAsync(explorerId, socialChallenge.ThematicChallengeId);
        var thematicParticipation = existingThematicParticipation
            ?? _chainLoader.StartParticipation(explorerId, socialChallenge.ThematicChallengeId);

        var execution = _socialChallengePlay.Activate(socialChallenge, currentExecution, thematicChallenge,
            thematicParticipation, explorerId,
            new Position(new Location(position.Latitude, position.Longitude), position.SetAt), DateTime.UtcNow);
        if (execution != currentExecution)
        {
            _executionRepository.Add(execution);
        }
        _chainLoader.StoreIfStarted(existingThematicParticipation, thematicParticipation);

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReportPositionAsync(Guid socialChallengeId, Guid explorerId)
    {
        var now = DateTime.UtcNow;
        var socialChallenge = await GetSocialChallengeAsync(socialChallengeId);
        var position = await GetPositionAsync(explorerId);
        var execution = await _executionRepository.GetLatestForExplorerAsync(socialChallengeId, explorerId);
        if (execution is null)
        {
            throw new NotFoundException($"You have not activated social challenge {socialChallengeId}.");
        }
        var day = socialChallenge.ActivePeriod.DayOf(now);
        var rewardedToday = await _executionRepository.GetRewardedExplorerIdsAsync(socialChallengeId, day.From, day.To);
        var participantExperiences = new List<ExplorerExperience>();
        foreach (var participant in execution.Participants)
        {
            participantExperiences.Add(await _explorerExperienceLoader.LoadAsync(participant.ExplorerId));
        }
        // P8 of thematic challenge solving: the chain progresses for the explorer who started the execution.
        var thematicChallenge = await _chainLoader.GetThematicChallengeAsync(socialChallenge.ThematicChallengeId);
        var starterParticipation = await _chainLoader.GetParticipationAsync(execution.StartedBy, socialChallenge.ThematicChallengeId);
        var chainChallengeIds = await _chainLoader.GetChallengeIdsAsync(socialChallenge.ThematicChallengeId);

        _socialChallengePlay.Report(socialChallenge, execution, explorerId,
            new Position(new Location(position.Latitude, position.Longitude), position.SetAt), now, rewardedToday,
            participantExperiences, thematicChallenge, starterParticipation, chainChallengeIds);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<CurrentPosition> GetPositionAsync(Guid explorerId)
    {
        var position = await _mapsApi.GetCurrentPositionAsync(explorerId);
        if (position is null)
        {
            throw new DomainException("Set your position on the map first.");
        }
        return position;
    }

    private async Task<SocialChallenge> GetSocialChallengeAsync(Guid socialChallengeId)
    {
        var socialChallenge = await _socialChallengeRepository.GetByIdAsync(socialChallengeId);
        if (socialChallenge is null)
        {
            throw new NotFoundException($"Social challenge {socialChallengeId} does not exist.");
        }
        return socialChallenge;
    }
}

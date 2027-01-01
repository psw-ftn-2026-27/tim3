using Games.Application.ExplorerExperiences;
using Games.Application.Races;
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
    private readonly RaceLoader _raceLoader;
    private readonly RaceEndNotifier _raceEndNotifier;
    private readonly IUnitOfWork _unitOfWork;

    public SocialChallengePlayingService(
        ISocialChallengeRepository socialChallengeRepository,
        ISocialChallengeExecutionRepository executionRepository,
        IMapsApi mapsApi,
        SocialChallengePlay socialChallengePlay,
        ExplorerExperienceLoader explorerExperienceLoader,
        ThematicChallengeChainLoader chainLoader,
        RaceLoader raceLoader,
        RaceEndNotifier raceEndNotifier,
        IUnitOfWork unitOfWork)
    {
        _socialChallengeRepository = socialChallengeRepository;
        _executionRepository = executionRepository;
        _mapsApi = mapsApi;
        _socialChallengePlay = socialChallengePlay;
        _explorerExperienceLoader = explorerExperienceLoader;
        _chainLoader = chainLoader;
        _raceLoader = raceLoader;
        _raceEndNotifier = raceEndNotifier;
        _unitOfWork = unitOfWork;
    }

    public async Task ActivateAsync(Guid socialChallengeId, Guid explorerId, Guid? lobbyId)
    {
        var now = DateTime.UtcNow;
        var socialChallenge = await GetSocialChallengeAsync(socialChallengeId);
        var position = await GetPositionAsync(explorerId);
        var race = await _raceLoader.LoadForActivationAsync(explorerId, lobbyId, now);
        var teamId = lobbyId is null ? null : race?.ParticipantOf(explorerId)?.TeamId;
        var currentExecution = await _executionRepository.GetActiveAsync(socialChallengeId, teamId);
        var chain = await _chainLoader.LoadAsync(explorerId, socialChallenge.ChainMembership?.ThematicChallengeId);

        var execution = _socialChallengePlay.Activate(socialChallenge, currentExecution, chain, lobbyId, race, explorerId,
            new Position(new Location(position.Latitude, position.Longitude), position.SetAt), now);
        if (execution != currentExecution)
        {
            _executionRepository.Add(execution);
        }
        await _chainLoader.StoreIfStartedAsync(chain);

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReportPositionAsync(Guid socialChallengeId, Guid explorerId, Guid? lobbyId)
    {
        var now = DateTime.UtcNow;
        var socialChallenge = await GetSocialChallengeAsync(socialChallengeId);
        var position = await GetPositionAsync(explorerId);
        var run = await _raceLoader.LoadRunAsync(explorerId, lobbyId, now);
        // P10 of racing: a team in a race has its own execution.
        var execution = run is null
            ? await _executionRepository.GetLatestForExplorerAsync(socialChallengeId, explorerId)
            : await _executionRepository.GetLatestOfTeamAsync(socialChallengeId, run.Race.ParticipantOf(explorerId)?.TeamId);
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
        var starterChain = await _chainLoader.LoadAsync(execution.StartedBy, socialChallenge.ChainMembership?.ThematicChallengeId);

        _socialChallengePlay.Report(socialChallenge, execution, explorerId,
            new Position(new Location(position.Latitude, position.Longitude), position.SetAt), now, rewardedToday,
            participantExperiences, starterChain, run);
        await _unitOfWork.SaveChangesAsync();

        await _raceEndNotifier.NotifyOthersIfClosedAsync(run?.Race, explorerId);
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

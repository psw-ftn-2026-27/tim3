using Games.Application.ExplorerExperiences;
using Games.Application.LocationChallengeParticipations;
using Games.Application.LocationChallenges;
using Games.Application.Races;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Maps.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.LocationChallengeSolving;

public sealed class LocationChallengeSolvingService
{
    private readonly ILocationChallengeRepository _locationChallengeRepository;
    private readonly ILocationChallengeParticipationRepository _participationRepository;
    private readonly LocationChallengeHunt _hunt;
    private readonly IMapsApi _mapsApi;
    private readonly ExplorerExperienceLoader _explorerExperienceLoader;
    private readonly ThematicChallengeChainLoader _chainLoader;
    private readonly RaceLoader _raceLoader;
    private readonly RaceEndNotifier _raceEndNotifier;
    private readonly IUnitOfWork _unitOfWork;

    public LocationChallengeSolvingService(
        ILocationChallengeRepository locationChallengeRepository,
        ILocationChallengeParticipationRepository participationRepository,
        LocationChallengeHunt hunt,
        IMapsApi mapsApi,
        ExplorerExperienceLoader explorerExperienceLoader,
        ThematicChallengeChainLoader chainLoader,
        RaceLoader raceLoader,
        RaceEndNotifier raceEndNotifier,
        IUnitOfWork unitOfWork)
    {
        _locationChallengeRepository = locationChallengeRepository;
        _participationRepository = participationRepository;
        _hunt = hunt;
        _mapsApi = mapsApi;
        _explorerExperienceLoader = explorerExperienceLoader;
        _chainLoader = chainLoader;
        _raceLoader = raceLoader;
        _raceEndNotifier = raceEndNotifier;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> ActivateAsync(Guid explorerId, Guid locationChallengeId, Guid? lobbyId)
    {
        var now = DateTime.UtcNow;
        var position = await GetPositionAsync(explorerId);
        var locationChallenge = await GetLocationChallengeAsync(locationChallengeId);
        // P3 holds within one race or thematic challenge, and separately outside chains.
        var explorerParticipations = lobbyId is null
            ? await _participationRepository.GetByExplorerInThematicChallengeAsync(explorerId,
                locationChallenge.ChainMembership?.ThematicChallengeId)
            : await _participationRepository.GetByExplorerInLobbyAsync(explorerId, lobbyId.Value);
        var extraMetres = Random.Shared.NextDouble() * LocationChallengeHunt.MaximumExtraMetres;
        var chain = await _chainLoader.LoadAsync(explorerId, locationChallenge.ChainMembership?.ThematicChallengeId);
        var race = await _raceLoader.LoadForActivationAsync(explorerId, lobbyId, now);

        var participation = _hunt.Activate(explorerId, locationChallenge, explorerParticipations, chain, lobbyId, race,
            position, extraMetres, now);
        if (!explorerParticipations.Contains(participation))
        {
            _participationRepository.Add(participation);
        }
        await _chainLoader.StoreIfStartedAsync(chain);
        await _unitOfWork.SaveChangesAsync();

        return participation.Id;
    }

    public async Task CheckLocationAsync(Guid explorerId, Guid locationChallengeId, Guid? lobbyId)
    {
        var now = DateTime.UtcNow;
        var position = await GetPositionAsync(explorerId);
        var locationChallenge = await GetLocationChallengeAsync(locationChallengeId);
        var participation = await _participationRepository.GetAsync(explorerId, locationChallengeId, lobbyId);
        if (participation is null)
        {
            throw new NotFoundException($"You have not activated location challenge {locationChallengeId}.");
        }
        var explorerExperience = await _explorerExperienceLoader.LoadAsync(explorerId);
        var chain = await _chainLoader.LoadAsync(explorerId, locationChallenge.ChainMembership?.ThematicChallengeId);
        var run = await _raceLoader.LoadRunAsync(explorerId, lobbyId, now);

        _hunt.CheckLocation(locationChallenge, participation, explorerExperience, chain, run, position, now);
        await _unitOfWork.SaveChangesAsync();

        await _raceEndNotifier.NotifyOthersIfClosedAsync(run?.Race, explorerId);
    }

    private async Task<Location> GetPositionAsync(Guid explorerId)
    {
        var position = await _mapsApi.GetCurrentPositionAsync(explorerId);
        if (position is null)
        {
            throw new DomainException("Set your position on the map first.");
        }
        return new Location(position.Latitude, position.Longitude);
    }

    private async Task<LocationChallenge> GetLocationChallengeAsync(Guid locationChallengeId)
    {
        var locationChallenge = await _locationChallengeRepository.GetByIdAsync(locationChallengeId);
        if (locationChallenge is null)
        {
            throw new NotFoundException($"Location challenge {locationChallengeId} does not exist.");
        }
        return locationChallenge;
    }
}

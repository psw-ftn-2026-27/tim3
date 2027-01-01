using Games.Application.Competitions;
using Games.Application.Lobbies;
using Games.Application.Races;
using Games.Application.SocialChallenges;
using Games.Domain.Competitions;
using Games.Domain.Lobbies;
using Games.Domain.Locations;
using Maps.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.CompetitionLobbyGathering;

public sealed class CompetitionLobbyGatheringService
{
    private readonly ILobbyRepository _lobbyRepository;
    private readonly ICompetitionRepository _competitionRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly IRaceRepository _raceRepository;
    private readonly IMapsApi _mapsApi;
    private readonly CompetitionGathering _competitionGathering;
    private readonly IUnitOfWork _unitOfWork;

    public CompetitionLobbyGatheringService(
        ILobbyRepository lobbyRepository,
        ICompetitionRepository competitionRepository,
        ISocialChallengeRepository socialChallengeRepository,
        IRaceRepository raceRepository,
        IMapsApi mapsApi,
        CompetitionGathering competitionGathering,
        IUnitOfWork unitOfWork)
    {
        _lobbyRepository = lobbyRepository;
        _competitionRepository = competitionRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _raceRepository = raceRepository;
        _mapsApi = mapsApi;
        _competitionGathering = competitionGathering;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> OpenAsync(Guid competitionId, Guid explorerId)
    {
        var competition = await GetCompetitionAsync(competitionId);
        var socialChallenges = await _socialChallengeRepository.GetByCompetitionAsync(competitionId);
        var latestOfCompetition = await _lobbyRepository.GetLatestOfCompetitionAsync(competitionId);
        var latestOpenedByExplorer = await _lobbyRepository.GetLatestOpenedByAsync(explorerId);

        var lobby = _competitionGathering.Open(competition, socialChallenges, latestOfCompetition,
            latestOpenedByExplorer, explorerId, DateTime.UtcNow);
        _lobbyRepository.Add(lobby);
        await _unitOfWork.SaveChangesAsync();

        return lobby.Id;
    }

    public async Task JoinAsync(Guid lobbyId, Guid explorerId)
    {
        var lobby = await GetLobbyAsync(lobbyId);
        var competition = await GetCompetitionAsync(lobby.CompetitionId);
        var latestJoinedByExplorer = await _lobbyRepository.GetLatestJoinedByAsync(explorerId);
        var latestRace = latestJoinedByExplorer is null
            ? null
            : await _raceRepository.GetByLobbyAsync(latestJoinedByExplorer.Id);
        var position = await _mapsApi.GetCurrentPositionAsync(explorerId);
        if (position is null)
        {
            throw new DomainException("Set your position on the map first.");
        }

        _competitionGathering.Join(competition, lobby, latestJoinedByExplorer, latestRace, explorerId,
            new Position(new Location(position.Latitude, position.Longitude), position.SetAt), DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task LeaveAsync(Guid lobbyId, Guid explorerId)
    {
        var lobby = await GetLobbyAsync(lobbyId);

        lobby.Leave(explorerId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task StartAsync(Guid lobbyId, Guid explorerId)
    {
        var lobby = await GetLobbyAsync(lobbyId);

        lobby.Start(explorerId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CloseAsync(Guid lobbyId, Guid explorerId)
    {
        var lobby = await GetLobbyAsync(lobbyId);

        lobby.Close(explorerId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Lobby> GetLobbyAsync(Guid lobbyId)
    {
        var lobby = await _lobbyRepository.GetByIdAsync(lobbyId);
        if (lobby is null)
        {
            throw new NotFoundException($"Lobby {lobbyId} does not exist.");
        }
        return lobby;
    }

    private async Task<Competition> GetCompetitionAsync(Guid competitionId)
    {
        var competition = await _competitionRepository.GetByIdAsync(competitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {competitionId} does not exist.");
        }
        return competition;
    }
}

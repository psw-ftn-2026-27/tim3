using Games.Application.Lobbies;
using Games.Domain.Lobbies;
using Shared.Domain.Exceptions;

namespace Games.Application.LobbyTeamForming;

public sealed class LobbyTeamFormingService
{
    private readonly ILobbyRepository _lobbyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LobbyTeamFormingService(ILobbyRepository lobbyRepository, IUnitOfWork unitOfWork)
    {
        _lobbyRepository = lobbyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateTeamAsync(Guid lobbyId, Guid explorerId, TeamNameDto dto)
    {
        var lobby = await GetLobbyAsync(lobbyId);

        var team = lobby.CreateTeam(explorerId, dto.Name, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        return team.Id;
    }

    public async Task JoinTeamAsync(Guid lobbyId, Guid teamId, Guid explorerId)
    {
        var lobby = await GetLobbyAsync(lobbyId);

        lobby.JoinTeam(explorerId, teamId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task LeaveTeamAsync(Guid lobbyId, Guid explorerId)
    {
        var lobby = await GetLobbyAsync(lobbyId);

        lobby.LeaveTeam(explorerId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RenameTeamAsync(Guid lobbyId, Guid teamId, Guid explorerId, TeamNameDto dto)
    {
        var lobby = await GetLobbyAsync(lobbyId);

        lobby.RenameTeam(explorerId, teamId, dto.Name, DateTime.UtcNow);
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
}

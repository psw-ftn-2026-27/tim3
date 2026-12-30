using Games.Application.LobbyTeamForming;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/lobbies/{lobbyId:guid}/teams")]
[Authorize(Roles = "explorer")]
public sealed class LobbyTeamFormingController : ControllerBase
{
    private readonly LobbyTeamFormingService _teamFormingService;

    public LobbyTeamFormingController(LobbyTeamFormingService teamFormingService)
    {
        _teamFormingService = teamFormingService;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(Guid lobbyId, TeamNameDto dto)
    {
        return await _teamFormingService.CreateTeamAsync(lobbyId, User.GetUserId(), dto);
    }

    [HttpPost("{teamId:guid}/join")]
    public async Task<ActionResult> Join(Guid lobbyId, Guid teamId)
    {
        await _teamFormingService.JoinTeamAsync(lobbyId, teamId, User.GetUserId());
        return NoContent();
    }

    [HttpPost("leave")]
    public async Task<ActionResult> Leave(Guid lobbyId)
    {
        await _teamFormingService.LeaveTeamAsync(lobbyId, User.GetUserId());
        return NoContent();
    }

    [HttpPut("{teamId:guid}/name")]
    public async Task<ActionResult> Rename(Guid lobbyId, Guid teamId, TeamNameDto dto)
    {
        await _teamFormingService.RenameTeamAsync(lobbyId, teamId, User.GetUserId(), dto);
        return NoContent();
    }
}

using Games.Application.CompetitionLobbyGathering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

// Gathering starts from a competition and goes on in its lobby, so the routes cover both.
[ApiController]
[Route("api/games")]
[Authorize(Roles = "explorer")]
public sealed class CompetitionLobbyGatheringController : ControllerBase
{
    private readonly CompetitionLobbyGatheringService _gatheringService;
    private readonly CompetitionLobbyGatheringQueries _gatheringQueries;

    public CompetitionLobbyGatheringController(
        CompetitionLobbyGatheringService gatheringService,
        CompetitionLobbyGatheringQueries gatheringQueries)
    {
        _gatheringService = gatheringService;
        _gatheringQueries = gatheringQueries;
    }

    [HttpGet("competitions/active")]
    public async Task<ActionResult<PageResult<ActiveCompetitionDto>>> GetActiveCompetitions([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _gatheringQueries.GetActiveCompetitionsAsync(page, pageSize);
    }

    [HttpPost("competitions/{competitionId:guid}/lobbies")]
    public async Task<ActionResult<Guid>> Open(Guid competitionId)
    {
        return await _gatheringService.OpenAsync(competitionId, User.GetUserId());
    }

    [HttpGet("lobbies/{id:guid}")]
    public async Task<ActionResult<LobbyDto>> GetLobby(Guid id)
    {
        return await _gatheringQueries.GetLobbyAsync(id);
    }

    [HttpPost("lobbies/{id:guid}/join")]
    public async Task<ActionResult> Join(Guid id)
    {
        await _gatheringService.JoinAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("lobbies/{id:guid}/leave")]
    public async Task<ActionResult> Leave(Guid id)
    {
        await _gatheringService.LeaveAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("lobbies/{id:guid}/start")]
    public async Task<ActionResult> Start(Guid id)
    {
        await _gatheringService.StartAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("lobbies/{id:guid}/close")]
    public async Task<ActionResult> Close(Guid id)
    {
        await _gatheringService.CloseAsync(id, User.GetUserId());
        return NoContent();
    }
}

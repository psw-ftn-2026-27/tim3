using Games.Application.CompetitionRacing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

// A lobby has at most one race, so the race is found by its lobby.
[ApiController]
[Route("api/games/lobbies/{lobbyId:guid}/race")]
[Authorize(Roles = "explorer")]
public sealed class CompetitionRacingController : ControllerBase
{
    private readonly CompetitionRacingService _racingService;
    private readonly CompetitionRacingQueries _racingQueries;

    public CompetitionRacingController(
        CompetitionRacingService racingService,
        CompetitionRacingQueries racingQueries)
    {
        _racingService = racingService;
        _racingQueries = racingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<RaceDto>> GetRace(Guid lobbyId)
    {
        return await _racingQueries.GetRaceAsync(lobbyId, User.GetUserId());
    }

    [HttpPost("abandon")]
    public async Task<ActionResult> Abandon(Guid lobbyId)
    {
        await _racingService.AbandonAsync(lobbyId, User.GetUserId());
        return NoContent();
    }
}

using Games.Application.ThematicChallengeSolving;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/thematic-challenges/solving")]
[Authorize(Roles = "explorer")]
public sealed class ThematicChallengeSolvingController : ControllerBase
{
    private readonly ThematicChallengeSolvingService _solvingService;
    private readonly ThematicChallengeSolvingQueries _solvingQueries;

    public ThematicChallengeSolvingController(
        ThematicChallengeSolvingService solvingService,
        ThematicChallengeSolvingQueries solvingQueries)
    {
        _solvingService = solvingService;
        _solvingQueries = solvingQueries;
    }

    [HttpGet("current")]
    public async Task<ActionResult<CurrentThematicChallengesToSolveDto>> GetCurrent()
    {
        return await _solvingQueries.GetCurrentAsync(User.GetUserId());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ThematicChallengePlayDto>> GetById(Guid id)
    {
        return await _solvingQueries.GetByIdAsync(User.GetUserId(), id);
    }

    [HttpPost("{id:guid}/deactivation")]
    public async Task<ActionResult> Deactivate(Guid id)
    {
        await _solvingService.DeactivateAsync(User.GetUserId(), id);
        return NoContent();
    }
}

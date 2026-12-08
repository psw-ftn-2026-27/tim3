using Games.Application.ThematicChallengeLifecycle;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/thematic-challenges")]
[Authorize(Roles = "administrator")]
public sealed class ThematicChallengeLifecycleController : ControllerBase
{
    private readonly ThematicChallengeLifecycleService _lifecycleService;

    public ThematicChallengeLifecycleController(ThematicChallengeLifecycleService lifecycleService)
    {
        _lifecycleService = lifecycleService;
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult> Publish(Guid id)
    {
        await _lifecycleService.PublishAsync(id);
        return NoContent();
    }
}

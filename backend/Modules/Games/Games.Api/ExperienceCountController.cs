using Games.Application.ExperienceCount;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/experience")]
[Authorize(Roles = "explorer")]
public sealed class ExperienceCountController : ControllerBase
{
    private readonly ExperienceCountQueries _experienceCountQueries;

    public ExperienceCountController(ExperienceCountQueries experienceCountQueries)
    {
        _experienceCountQueries = experienceCountQueries;
    }

    [HttpGet]
    public async Task<ActionResult<TotalExperienceDto>> GetTotal()
    {
        return await _experienceCountQueries.GetTotalAsync(User.GetUserId());
    }
}

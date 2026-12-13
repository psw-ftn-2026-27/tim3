using Games.Application.ExperienceProgress;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/experience")]
[Authorize(Roles = "explorer")]
public sealed class ExperienceProgressController : ControllerBase
{
    private readonly ExperienceProgressQueries _experienceProgressQueries;

    public ExperienceProgressController(ExperienceProgressQueries experienceProgressQueries)
    {
        _experienceProgressQueries = experienceProgressQueries;
    }

    [HttpGet("progress")]
    public async Task<ActionResult<ExperienceProgressDto>> GetProgress()
    {
        return await _experienceProgressQueries.GetProgressAsync(User.GetUserId());
    }

    [HttpGet("history")]
    public async Task<ActionResult<PageResult<ExperienceGainDto>>> GetExperienceHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _experienceProgressQueries.GetExperienceHistoryAsync(User.GetUserId(), page, pageSize);
    }
}

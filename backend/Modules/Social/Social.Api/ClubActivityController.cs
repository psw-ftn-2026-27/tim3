using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Social.Application.ClubActivity;

namespace Social.Api;

[ApiController]
[Route("api/social/clubs")]
[Authorize]
public sealed class ClubActivityController : ControllerBase
{
    private readonly ClubActivityQueries _activityQueries;

    public ClubActivityController(ClubActivityQueries activityQueries)
    {
        _activityQueries = activityQueries;
    }

    [HttpGet("{id:guid}/activity")]
    public async Task<ActionResult<ClubActivityDto>> GetActivity(Guid id)
    {
        return await _activityQueries.GetClubActivityAsync(id);
    }
}

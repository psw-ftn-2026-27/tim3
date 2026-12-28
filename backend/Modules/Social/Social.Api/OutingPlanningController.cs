using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.OutingPlanning;

namespace Social.Api;

[ApiController]
[Route("api/social/clubs")]
[Authorize]
public sealed class OutingPlanningController : ControllerBase
{
    private readonly OutingPlanningService _planningService;
    private readonly OutingPlanningQueries _planningQueries;

    public OutingPlanningController(
        OutingPlanningService planningService,
        OutingPlanningQueries planningQueries)
    {
        _planningService = planningService;
        _planningQueries = planningQueries;
    }

    [HttpGet("{id:guid}/outings/scheduled")]
    public async Task<ActionResult<ScheduledOutingDto>> GetScheduledOuting(Guid id)
    {
        return await _planningQueries.GetScheduledOutingAsync(User.GetUserId(), id);
    }

    [HttpPost("{id:guid}/outings")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult<Guid>> Schedule(Guid id, ScheduleOutingDto dto)
    {
        return await _planningService.ScheduleAsync(User.GetUserId(), id, dto);
    }

    [HttpPost("{id:guid}/outings/{outingId:guid}/cancel")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> Cancel(Guid id, Guid outingId)
    {
        await _planningService.CancelAsync(User.GetUserId(), id, outingId);
        return NoContent();
    }
}

using Exploration.Application.VisitPlanning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize]
public sealed class VisitPlanningController : ControllerBase
{
    private readonly VisitPlanningQueries _planningQueries;

    public VisitPlanningController(VisitPlanningQueries planningQueries)
    {
        _planningQueries = planningQueries;
    }

    [HttpGet("{id:guid}/slot-assessment")]
    public async Task<ActionResult<AssessmentResultDto>> GetSlotAssessment(
        Guid id, [FromQuery] VisitSlotInputDto dto)
    {
        return await _planningQueries.GetSlotAssessmentAsync(User.GetUserId(), id, dto);
    }
}

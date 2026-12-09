using Exploration.Application.TourExecuting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-executions")]
[Authorize(Roles = "explorer")]
public sealed class TourExecutingController : ControllerBase
{
    private readonly TourExecutingService _executingService;
    private readonly TourExecutingQueries _executingQueries;

    public TourExecutingController(
        TourExecutingService executingService,
        TourExecutingQueries executingQueries)
    {
        _executingService = executingService;
        _executingQueries = executingQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Start(StartTourDto dto)
    {
        return await _executingService.StartAsync(User.GetUserId(), dto.TourId);
    }

    [HttpPost("active/abandon")]
    public async Task<ActionResult> Abandon()
    {
        await _executingService.AbandonAsync(User.GetUserId());
        return NoContent();
    }

    [HttpPost("active/check")]
    public async Task<ActionResult> Check()
    {
        await _executingService.CheckAsync(User.GetUserId());
        return NoContent();
    }

    [HttpGet("active")]
    public async Task<ActionResult<ActiveTourDto>> GetActive()
    {
        return await _executingQueries.GetActiveAsync(User.GetUserId());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TourExecutionDto>> GetById(Guid id)
    {
        return await _executingQueries.GetByIdAsync(User.GetUserId(), id);
    }
}

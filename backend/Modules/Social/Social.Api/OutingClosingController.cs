using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.OutingClosing;

namespace Social.Api;

[ApiController]
[Route("api/social/clubs")]
[Authorize]
public sealed class OutingClosingController : ControllerBase
{
    private readonly OutingClosingService _closingService;
    private readonly OutingClosingQueries _closingQueries;

    public OutingClosingController(
        OutingClosingService closingService,
        OutingClosingQueries closingQueries)
    {
        _closingService = closingService;
        _closingQueries = closingQueries;
    }

    [HttpGet("{id:guid}/outings/awaiting-wrap-up")]
    public async Task<ActionResult<List<AwaitingOutingDto>>> GetAwaitingOutings(Guid id)
    {
        return await _closingQueries.GetAwaitingOutingsAsync(User.GetUserId(), id);
    }

    [HttpGet("{id:guid}/outings/{outingId:guid}/wrap-up")]
    public async Task<ActionResult<OutingWrapUpDto>> GetWrapUp(Guid id, Guid outingId)
    {
        return await _closingQueries.GetWrapUpAsync(User.GetUserId(), id, outingId);
    }

    [HttpPost("{id:guid}/outings/{outingId:guid}/attendance")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult<Guid>> RecordAttendance(Guid id, Guid outingId, RecordAttendanceDto dto)
    {
        return await _closingService.RecordAttendanceAsync(User.GetUserId(), id, outingId, dto);
    }
}

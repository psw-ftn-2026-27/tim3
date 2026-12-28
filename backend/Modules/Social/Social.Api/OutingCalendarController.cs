using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.OutingCalendar;

namespace Social.Api;

[ApiController]
[Route("api/social/clubs")]
[Authorize]
public sealed class OutingCalendarController : ControllerBase
{
    private readonly OutingCalendarService _calendarService;
    private readonly OutingCalendarQueries _calendarQueries;

    public OutingCalendarController(
        OutingCalendarService calendarService,
        OutingCalendarQueries calendarQueries)
    {
        _calendarService = calendarService;
        _calendarQueries = calendarQueries;
    }

    [HttpGet("{id:guid}/outings/calendar")]
    public async Task<ActionResult<ClubCalendarDto>> GetCalendar(Guid id)
    {
        return await _calendarQueries.GetCalendarAsync(User.GetUserId(), id);
    }

    [HttpPost("{id:guid}/outings/{outingId:guid}/parcels/{day}/open")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> OpenParcel(Guid id, Guid outingId, DateOnly day)
    {
        await _calendarService.OpenParcelAsync(User.GetUserId(), id, outingId, day);
        return NoContent();
    }

    [HttpPost("{id:guid}/outings/{outingId:guid}/parcels/{day}/answers")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult<AnswerOutcomeDto>> SubmitAnswer(Guid id, Guid outingId, DateOnly day, SubmitAnswerDto dto)
    {
        return await _calendarService.SubmitAnswerAsync(User.GetUserId(), id, outingId, day, dto);
    }

    [HttpPost("{id:guid}/outings/{outingId:guid}/invitation/dismiss")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> DismissInvitation(Guid id, Guid outingId)
    {
        await _calendarService.DismissInvitationAsync(User.GetUserId(), id, outingId);
        return NoContent();
    }
}

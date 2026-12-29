using Exploration.Application.TourSuggesting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-suggestions")]
[Authorize(Roles = "explorer")]
public sealed class TourSuggestingController : ControllerBase
{
    private readonly TourSuggestingService _suggestingService;
    private readonly TourSuggestingQueries _suggestingQueries;

    public TourSuggestingController(
        TourSuggestingService suggestingService,
        TourSuggestingQueries suggestingQueries)
    {
        _suggestingService = suggestingService;
        _suggestingQueries = suggestingQueries;
    }

    [HttpGet("after-execution/{executionId:guid}")]
    public async Task<ActionResult<NextTourDto>> GetNextTour(Guid executionId)
    {
        return await _suggestingQueries.GetNextTourAsync(User.GetUserId(), executionId);
    }

    [HttpPost("{tourId:guid}/dismiss")]
    public async Task<ActionResult> Dismiss(Guid tourId)
    {
        await _suggestingService.DismissAsync(User.GetUserId(), tourId);
        return NoContent();
    }
}

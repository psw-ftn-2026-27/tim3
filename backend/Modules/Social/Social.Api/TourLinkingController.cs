using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;
using Social.Application.TourLinking;

namespace Social.Api;

[ApiController]
[Route("api/social/tour-linking")]
[Authorize(Roles = "explorer")]
public sealed class TourLinkingController : ControllerBase
{
    private readonly TourLinkingQueries _tourLinkingQueries;

    public TourLinkingController(TourLinkingQueries tourLinkingQueries)
    {
        _tourLinkingQueries = tourLinkingQueries;
    }

    [HttpGet("available-tours")]
    public async Task<ActionResult<PageResult<AvailableTourDto>>> SearchAvailableTours(
        [FromQuery] string text = "", [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _tourLinkingQueries.SearchAvailableToursAsync(text, page, pageSize);
    }
}

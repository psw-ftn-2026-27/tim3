using Exploration.Application.TourReviewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize]
public sealed class TourReviewingController : ControllerBase
{
    private readonly TourReviewingService _reviewingService;
    private readonly TourReviewingQueries _reviewingQueries;

    public TourReviewingController(TourReviewingService reviewingService, TourReviewingQueries reviewingQueries)
    {
        _reviewingService = reviewingService;
        _reviewingQueries = reviewingQueries;
    }

    [HttpGet("{id:guid}/reviews")]
    public async Task<ActionResult<TourReviewsDto>> GetTourReviews(Guid id)
    {
        return await _reviewingQueries.GetTourReviewsAsync(id, User.GetUserId());
    }

    [HttpPost("{id:guid}/reviews")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> Write(Guid id, ReviewInputDto dto)
    {
        await _reviewingService.WriteAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{id:guid}/reviews/mine")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> Edit(Guid id, ReviewInputDto dto)
    {
        await _reviewingService.EditAsync(id, User.GetUserId(), dto);
        return NoContent();
    }
}

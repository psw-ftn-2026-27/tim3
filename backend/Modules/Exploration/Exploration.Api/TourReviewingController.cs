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
    private readonly TourReviewingQueries _reviewingQueries;

    public TourReviewingController(TourReviewingQueries reviewingQueries)
    {
        _reviewingQueries = reviewingQueries;
    }

    [HttpGet("{id:guid}/reviews")]
    public async Task<ActionResult<TourReviewsDto>> GetTourReviews(Guid id)
    {
        return await _reviewingQueries.GetTourReviewsAsync(id, User.GetUserId());
    }
}

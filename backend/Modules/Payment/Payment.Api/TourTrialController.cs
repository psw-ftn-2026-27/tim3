using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.TourTrial;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/trials")]
[Authorize(Roles = "explorer")]
public sealed class TourTrialController : ControllerBase
{
    private readonly TourTrialQueries _queries;
    private readonly TourTrialService _service;

    public TourTrialController(TourTrialQueries queries, TourTrialService service)
    {
        _queries = queries;
        _service = service;
    }

    [HttpGet("{tourId:guid}/offer")]
    public async Task<ActionResult<TrialOfferDto>> GetTrialOffer(Guid tourId)
    {
        return await _queries.GetTrialOfferAsync(tourId);
    }

    [HttpPost("{tourId:guid}")]
    public async Task<ActionResult> StartTrial(Guid tourId)
    {
        await _service.StartTrialAsync(User.GetUserId(), tourId);
        return NoContent();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.TourSubscription;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/subscription")]
[Authorize(Roles = "explorer")]
public sealed class TourSubscriptionController : ControllerBase
{
    private readonly TourSubscriptionService _service;
    private readonly TourSubscriptionQueries _queries;

    public TourSubscriptionController(TourSubscriptionService service, TourSubscriptionQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<SubscriptionDto>> GetMySubscription()
    {
        return await _queries.GetMySubscriptionAsync(User.GetUserId());
    }

    [HttpPost]
    public async Task<ActionResult> Subscribe(SubscribeDto dto)
    {
        await _service.SubscribeAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("cancel")]
    public async Task<ActionResult> Cancel()
    {
        await _service.CancelAsync(User.GetUserId());
        return NoContent();
    }

    [HttpPost("resume")]
    public async Task<ActionResult> Resume()
    {
        await _service.ResumeAsync(User.GetUserId());
        return NoContent();
    }

    [HttpPut("next-tier")]
    public async Task<ActionResult> ChooseNextTier(NextTierDto dto)
    {
        await _service.ChooseNextTierAsync(User.GetUserId(), dto);
        return NoContent();
    }
}

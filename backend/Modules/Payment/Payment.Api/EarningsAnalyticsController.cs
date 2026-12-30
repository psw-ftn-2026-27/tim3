using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.EarningsAnalytics;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/earnings")]
[Authorize(Roles = "explorer")]
public sealed class EarningsAnalyticsController : ControllerBase
{
    private readonly EarningsAnalyticsQueries _queries;

    public EarningsAnalyticsController(EarningsAnalyticsQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<EarningsDto>> GetMyEarnings()
    {
        return await _queries.GetMyEarningsAsync(User.GetUserId());
    }
}

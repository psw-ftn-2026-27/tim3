using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.TrialAnalytics;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/trials/analytics")]
[Authorize(Roles = "explorer")]
public sealed class TrialAnalyticsController : ControllerBase
{
    private readonly TrialAnalyticsQueries _queries;

    public TrialAnalyticsController(TrialAnalyticsQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<TrialAnalyticsDto>> GetMyTrialAnalytics()
    {
        return await _queries.GetMyTrialAnalyticsAsync(User.GetUserId());
    }
}

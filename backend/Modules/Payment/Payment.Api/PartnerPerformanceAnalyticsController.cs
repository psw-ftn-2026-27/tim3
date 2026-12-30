using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PartnerPerformanceAnalytics;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/partner-collections/analytics")]
[Authorize(Roles = "explorer")]
public sealed class PartnerPerformanceAnalyticsController : ControllerBase
{
    private readonly PartnerPerformanceAnalyticsQueries _queries;

    public PartnerPerformanceAnalyticsController(PartnerPerformanceAnalyticsQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PartnerPerformanceDto>> GetMyPartnerPerformance(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] Guid? collectionId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _queries.GetMyPartnerPerformanceAsync(User.GetUserId(), from, to, collectionId, page, pageSize);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.AuthorPartnerSalesAnalytics;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/partner-campaigns/analytics")]
[Authorize(Roles = "explorer")]
public sealed class AuthorPartnerSalesAnalyticsController : ControllerBase
{
    private readonly AuthorPartnerSalesAnalyticsQueries _queries;

    public AuthorPartnerSalesAnalyticsController(AuthorPartnerSalesAnalyticsQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<AuthorPartnerSalesAnalyticsDto>> GetMyPartnerSalesAnalytics(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] Guid? campaignId)
    {
        return await _queries.GetMyPartnerSalesAnalyticsAsync(User.GetUserId(), from, to, campaignId);
    }
}

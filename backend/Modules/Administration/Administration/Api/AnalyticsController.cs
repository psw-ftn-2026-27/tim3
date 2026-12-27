using Administration.Core.Analytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Administration.Api;

[ApiController]
[Route("api/administration/analytics")]
[Authorize(Roles = "administrator")]
public sealed class AnalyticsController : ControllerBase
{
    private readonly AnalyticsQueries _analyticsQueries;

    public AnalyticsController(AnalyticsQueries analyticsQueries)
    {
        _analyticsQueries = analyticsQueries;
    }

    [HttpGet("sales")]
    public async Task<ActionResult<SalesDto>> GetSales([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetSalesAsync(from, to);
    }

    [HttpGet("tour-activity")]
    public async Task<ActionResult<TourActivityDto>> GetTourActivity([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetTourActivityAsync(from, to);
    }

    [HttpGet("challenges")]
    public async Task<ActionResult<ChallengesDto>> GetChallenges([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetChallengesAsync(from, to);
    }

    [HttpGet("clubs")]
    public async Task<ActionResult<ClubsDto>> GetClubs([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetClubsAsync(from, to);
    }

    [HttpGet("funnel")]
    public async Task<ActionResult<FunnelDto>> GetFunnel([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetFunnelAsync(from, to);
    }

    [HttpGet("tours")]
    public async Task<ActionResult<PageResult<TourPerformanceDto>>> SearchTours([FromQuery] TourSearchDto search)
    {
        return await _analyticsQueries.SearchToursAsync(search);
    }
}

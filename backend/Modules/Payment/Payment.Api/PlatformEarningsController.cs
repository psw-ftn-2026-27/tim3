using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PlatformEarnings;

namespace Payment.Api;

[ApiController]
[Route("api/payment/platform-earnings")]
[Authorize(Roles = "administrator")]
public sealed class PlatformEarningsController : ControllerBase
{
    private readonly PlatformEarningsQueries _queries;

    public PlatformEarningsController(PlatformEarningsQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PlatformEarningsDto>> GetPlatformEarnings()
    {
        return await _queries.GetPlatformEarningsAsync();
    }
}

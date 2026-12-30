using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PartnerCollectionBrowsing;

namespace Payment.Api;

[ApiController]
[Route("api/payment/collections")]
[AllowAnonymous]
public sealed class PartnerCollectionBrowsingController : ControllerBase
{
    private readonly PartnerCollectionBrowsingQueries _queries;

    public PartnerCollectionBrowsingController(PartnerCollectionBrowsingQueries queries)
    {
        _queries = queries;
    }

    [HttpGet("{code:guid}")]
    public async Task<ActionResult<PublishedPartnerCollectionDto>> GetPublishedCollection(Guid code)
    {
        return await _queries.GetPublishedCollectionAsync(code);
    }
}

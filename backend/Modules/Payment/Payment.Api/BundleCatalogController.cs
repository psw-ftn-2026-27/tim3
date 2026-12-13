using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.BundleCatalog;
using Payment.Application.Bundles;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/bundles")]
[Authorize]
public sealed class BundleCatalogController : ControllerBase
{
    private readonly BundleCatalogQueries _queries;

    public BundleCatalogController(BundleCatalogQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<BundleSummaryDto>>> GetPublishedBundles([FromQuery] BundleCatalogFilterDto filter)
    {
        return await _queries.GetPublishedBundlesAsync(filter);
    }

    [HttpGet("{bundleId:guid}")]
    public async Task<ActionResult<BundlePreviewDto>> GetBundlePreview(Guid bundleId)
    {
        return await _queries.GetBundlePreviewAsync(User.GetUserId(), bundleId);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.BundlePurchasing;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/bundles/purchased")]
[Authorize(Roles = "explorer")]
public sealed class BundlePurchasingController : ControllerBase
{
    private readonly BundlePurchasingQueries _queries;

    public BundlePurchasingController(BundlePurchasingQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PurchasedBundleDto>>> GetMyPurchasedBundles(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _queries.GetMyPurchasedBundlesAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("{bundleId:guid}")]
    public async Task<ActionResult<PurchasedBundleDetailsDto>> GetPurchasedBundleDetails(Guid bundleId)
    {
        return await _queries.GetPurchasedBundleDetailsAsync(User.GetUserId(), bundleId);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.BundleAuthoring;
using Payment.Application.Bundles;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/bundles/manage")]
[Authorize(Roles = "explorer")]
public sealed class BundleAuthoringController : ControllerBase
{
    private readonly BundleAuthoringService _service;
    private readonly BundleAuthoringQueries _queries;

    public BundleAuthoringController(BundleAuthoringService service, BundleAuthoringQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<BundleSummaryDto>>> GetMyBundles(int page = 1, int pageSize = 20)
    {
        return await _queries.GetMyBundlesAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("{bundleId:guid}")]
    public async Task<ActionResult<BundleDetailsDto>> GetBundleDetails(Guid bundleId)
    {
        return await _queries.GetBundleDetailsAsync(User.GetUserId(), bundleId);
    }

    [HttpGet("eligible-tours")]
    public async Task<ActionResult<List<EligibleBundleTourDto>>> GetEligibleTours(string? name)
    {
        return await _queries.GetEligibleToursAsync(User.GetUserId(), name);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateBundle(SaveBundleDto dto)
    {
        var bundleId = await _service.CreateBundleAsync(User.GetUserId(), dto);
        return CreatedAtAction(nameof(GetBundleDetails), new { bundleId }, bundleId);
    }

    [HttpPut("{bundleId:guid}")]
    public async Task<ActionResult> UpdateBundle(Guid bundleId, SaveBundleDto dto)
    {
        await _service.UpdateBundleAsync(User.GetUserId(), bundleId, dto);
        return NoContent();
    }

    [HttpDelete("{bundleId:guid}")]
    public async Task<ActionResult> DeleteBundle(Guid bundleId)
    {
        await _service.DeleteBundleAsync(User.GetUserId(), bundleId);
        return NoContent();
    }

    [HttpPost("{bundleId:guid}/publish")]
    public async Task<ActionResult> PublishBundle(Guid bundleId)
    {
        await _service.PublishBundleAsync(User.GetUserId(), bundleId);
        return NoContent();
    }

    [HttpPost("{bundleId:guid}/archive")]
    public async Task<ActionResult> ArchiveBundle(Guid bundleId)
    {
        await _service.ArchiveBundleAsync(User.GetUserId(), bundleId);
        return NoContent();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PartnerCampaignAuthoring;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/partner-campaigns")]
[Authorize(Roles = "explorer")]
public sealed class PartnerCampaignAuthoringController : ControllerBase
{
    private readonly PartnerCampaignAuthoringService _service;
    private readonly PartnerCampaignAuthoringQueries _queries;

    public PartnerCampaignAuthoringController(PartnerCampaignAuthoringService service, PartnerCampaignAuthoringQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PartnerCampaignDto>>> GetMyCampaigns(int page = 1, int pageSize = 20)
    {
        return await _queries.GetMyCampaignsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("available-products")]
    public async Task<ActionResult<List<PartnerCampaignProductDto>>> GetAvailableProducts()
    {
        return await _queries.GetAvailableProductsAsync(User.GetUserId());
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateCampaign(CreatePartnerCampaignDto dto)
    {
        var campaignId = await _service.CreateCampaignAsync(User.GetUserId(), dto);
        return StatusCode(StatusCodes.Status201Created, campaignId);
    }

    [HttpPost("{campaignId:guid}/end")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> EndCampaign(Guid campaignId)
    {
        await _service.EndCampaignAsync(User.GetUserId(), campaignId);
        return NoContent();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PartnerCollectionAuthoring;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/partner-collections")]
[Authorize(Roles = "explorer")]
public sealed class PartnerCollectionAuthoringController : ControllerBase
{
    private readonly PartnerCollectionAuthoringService _service;
    private readonly PartnerCollectionAuthoringQueries _queries;

    public PartnerCollectionAuthoringController(
        PartnerCollectionAuthoringService service, PartnerCollectionAuthoringQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PartnerCollectionSummaryDto>>> GetMyCollections(int page = 1, int pageSize = 20)
    {
        return await _queries.GetMyCollectionsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("{collectionId:guid}")]
    public async Task<ActionResult<PartnerCollectionDto>> GetMyCollection(Guid collectionId)
    {
        return await _queries.GetMyCollectionAsync(User.GetUserId(), collectionId);
    }

    [HttpGet("offers")]
    public async Task<ActionResult<PageResult<PartnerOfferDto>>> SearchPartnerOffers(
        string? search, bool sortByCommission = false, int page = 1, int pageSize = 20)
    {
        return await _queries.SearchPartnerOffersAsync(User.GetUserId(), search, sortByCommission, page, pageSize);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateDraft(SavePartnerCollectionDto dto)
    {
        var collectionId = await _service.CreateDraftAsync(User.GetUserId(), dto);
        return CreatedAtAction(nameof(GetMyCollection), new { collectionId }, collectionId);
    }

    [HttpPut("{collectionId:guid}")]
    public async Task<ActionResult> UpdateDetails(Guid collectionId, SavePartnerCollectionDto dto)
    {
        await _service.UpdateDetailsAsync(User.GetUserId(), collectionId, dto);
        return NoContent();
    }

    [HttpPost("{collectionId:guid}/recommendations")]
    public async Task<ActionResult> AddRecommendation(Guid collectionId, AddPartnerRecommendationDto dto)
    {
        await _service.AddRecommendationAsync(User.GetUserId(), collectionId, dto);
        return NoContent();
    }

    [HttpDelete("{collectionId:guid}/recommendations/{productId:guid}")]
    public async Task<ActionResult> RemoveRecommendation(Guid collectionId, Guid productId)
    {
        await _service.RemoveRecommendationAsync(User.GetUserId(), collectionId, productId);
        return NoContent();
    }

    [HttpPost("{collectionId:guid}/recommendations/{productId:guid}/move")]
    public async Task<ActionResult> MoveRecommendation(
        Guid collectionId, Guid productId, MovePartnerRecommendationDto dto)
    {
        await _service.MoveRecommendationAsync(User.GetUserId(), collectionId, productId, dto);
        return NoContent();
    }

    [HttpPost("{collectionId:guid}/publish")]
    public async Task<ActionResult> Publish(Guid collectionId)
    {
        await _service.PublishAsync(User.GetUserId(), collectionId);
        return NoContent();
    }

    [HttpPost("{collectionId:guid}/withdraw")]
    public async Task<ActionResult> Withdraw(Guid collectionId)
    {
        await _service.WithdrawAsync(User.GetUserId(), collectionId);
        return NoContent();
    }
}

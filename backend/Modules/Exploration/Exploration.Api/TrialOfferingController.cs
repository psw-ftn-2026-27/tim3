using Exploration.Application.TrialOffering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class TrialOfferingController : ControllerBase
{
    private readonly TrialOfferingService _trialOfferingService;

    public TrialOfferingController(TrialOfferingService trialOfferingService)
    {
        _trialOfferingService = trialOfferingService;
    }

    [HttpPut("{id:guid}/trial")]
    public async Task<ActionResult> OfferTrial(Guid id, OfferTrialDto dto)
    {
        await _trialOfferingService.OfferTrialAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/trial")]
    public async Task<ActionResult> WithdrawTrial(Guid id)
    {
        await _trialOfferingService.WithdrawTrialAsync(id, User.GetUserId());
        return NoContent();
    }
}

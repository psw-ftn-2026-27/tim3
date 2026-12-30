using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.SubscriptionPricing;

namespace Payment.Api;

[ApiController]
[Route("api/payment/subscription-prices")]
[Authorize(Roles = "administrator")]
public sealed class SubscriptionPricingController : ControllerBase
{
    private readonly SubscriptionPricingService _service;
    private readonly SubscriptionPricingQueries _queries;

    public SubscriptionPricingController(SubscriptionPricingService service, SubscriptionPricingQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<SubscriptionPricesDto>> GetSubscriptionPrices()
    {
        return await _queries.GetSubscriptionPricesAsync();
    }

    [HttpPut]
    public async Task<ActionResult> ChangePrices(SubscriptionPricesDto dto)
    {
        await _service.ChangePricesAsync(dto);
        return NoContent();
    }
}

using Payment.Application.Subscriptions;

namespace Payment.Application.SubscriptionPricing;

public sealed class SubscriptionPricingQueries
{
    private readonly ISubscriptionPricesRepository _prices;

    public SubscriptionPricingQueries(ISubscriptionPricesRepository prices)
    {
        _prices = prices;
    }

    public async Task<SubscriptionPricesDto> GetSubscriptionPricesAsync()
    {
        var prices = await _prices.GetAsync();
        return new SubscriptionPricesDto(prices.RareInEc, prices.EpicInEc);
    }
}

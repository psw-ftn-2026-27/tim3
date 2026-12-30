using Payment.Application.Subscriptions;

namespace Payment.Application.SubscriptionPricing;

public sealed class SubscriptionPricingService
{
    private readonly ISubscriptionPricesRepository _prices;
    private readonly IUnitOfWork _unitOfWork;

    public SubscriptionPricingService(ISubscriptionPricesRepository prices, IUnitOfWork unitOfWork)
    {
        _prices = prices;
        _unitOfWork = unitOfWork;
    }

    public async Task ChangePricesAsync(SubscriptionPricesDto dto)
    {
        var prices = await _prices.GetAsync();
        prices.Change(dto.RareInEc, dto.EpicInEc);
        await _unitOfWork.SaveChangesAsync();
    }
}

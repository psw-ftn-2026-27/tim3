using Payment.Application.Subscriptions;
using Payment.Application.Wallets;
using Payment.Domain.Subscriptions;

namespace Payment.Application.SubscriptionSettlement;

// Called only by the daily job, never by a user.
public sealed class SubscriptionSettlementService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ISubscriptionPricesRepository _prices;
    private readonly IWalletRepository _wallets;
    private readonly SubscriptionRenewal _renewal;
    private readonly IUnitOfWork _unitOfWork;

    public SubscriptionSettlementService(
        ISubscriptionRepository subscriptions,
        ISubscriptionPricesRepository prices,
        IWalletRepository wallets,
        SubscriptionRenewal renewal,
        IUnitOfWork unitOfWork)
    {
        _subscriptions = subscriptions;
        _prices = prices;
        _wallets = wallets;
        _renewal = renewal;
        _unitOfWork = unitOfWork;
    }

    // Every subscriber has a wallet, because the first period was paid from it.
    public async Task SettleDueAsync()
    {
        var now = DateTime.UtcNow;
        var due = await _subscriptions.GetDueAsync(now);
        if (due.Count == 0)
        {
            return;
        }

        var wallets = await _wallets.GetByUserIdsAsync(due.Select(subscription => subscription.BuyerId).ToList());
        var prices = await _prices.GetAsync();
        foreach (var subscription in due)
        {
            _renewal.Renew(subscription, wallets.Single(wallet => wallet.UserId == subscription.BuyerId), prices, now);
        }

        await _unitOfWork.SaveChangesAsync();
    }
}

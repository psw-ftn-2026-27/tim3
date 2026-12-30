using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Subscriptions;

public sealed class SubscriptionPurchase
{
    // P3: the buyer pays the price they saw, or nothing changes (Prices P6).
    public void Subscribe(
        Subscription subscription, Wallet wallet, SubscriptionPrices prices, SubscriptionTier tier, int seenPriceInEc,
        DateTime moment)
    {
        if (subscription.BuyerId != wallet.UserId)
        {
            throw new DomainException("The subscription and wallet must belong to the same buyer.");
        }

        var price = prices.PriceOf(tier);
        if (seenPriceInEc != price)
        {
            throw new DomainException($"The price of {tier} has changed to {price} EC. Review it and confirm again.");
        }

        // Checked before the period starts, so a refused payment leaves the subscription as it was.
        if (!wallet.HasAtLeast(price))
        {
            throw new DomainException($"The wallet has insufficient EC for {tier}. Available: {wallet.Balance} EC; required: {price} EC.");
        }

        subscription.StartPeriod(tier, price, moment);
        wallet.PayForSubscription(tier, price, moment);
    }
}

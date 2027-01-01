using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Subscriptions;

public sealed class SubscriptionRenewal
{
    // Renewal P1, P3, P6, P9: a cancelled subscription ends, one with enough EC is charged the price
    // valid now, and one without stays unpaid and is charged nothing.
    public void Renew(Subscription subscription, Wallet wallet, SubscriptionPrices prices, DateTime moment)
    {
        if (subscription.BuyerId != wallet.UserId || !subscription.IsDueAt(moment))
        {
            throw new DomainException("Only a due subscription is renewed, from its buyer's wallet.");
        }

        if (subscription.RenewsAs is not SubscriptionTier tier)
        {
            subscription.EndAfterCancellation();
            return;
        }

        var price = prices.PriceOf(tier);
        if (!wallet.HasAtLeast(price))
        {
            subscription.MarkUnpaid();
            return;
        }

        subscription.Renew(price, moment);
        wallet.PayForSubscription(tier, price, moment);
    }
}

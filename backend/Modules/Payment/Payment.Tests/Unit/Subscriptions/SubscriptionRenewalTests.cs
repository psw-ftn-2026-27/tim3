using FluentAssertions;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Xunit;

namespace Payment.Tests.Unit.Subscriptions;

public sealed class SubscriptionRenewalTests
{
    private static readonly DateTime TenthOfJanuary = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime TenthOfFebruary = new(2027, 2, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_renewal_with_enough_ec_starts_the_next_period_at_the_end_of_the_last_with_the_chosen_tier_and_current_price()
    {
        var (subscription, wallet) = Subscribed(SubscriptionTier.Rare, 500);
        subscription.ChooseNextTier(SubscriptionTier.Epic, TenthOfJanuary.AddDays(5));
        var prices = new SubscriptionPrices(50, 150);
        prices.Change(60, 200);

        new SubscriptionRenewal().Renew(subscription, wallet, prices, TenthOfFebruary.AddHours(20));

        var renewed = subscription.Periods.Should().HaveCount(2).And.Subject.Last();
        renewed.Tier.Should().Be(SubscriptionTier.Epic);
        renewed.Term.StartsAt.Should().Be(TenthOfFebruary);
        renewed.PaidInEc.Should().Be(200);
        wallet.Balance.Should().Be(500 - 50 - 200);
    }

    [Fact]
    public void A_renewal_without_enough_ec_leaves_the_subscription_unpaid_and_takes_nothing()
    {
        var (subscription, wallet) = Subscribed(SubscriptionTier.Rare, 60);

        new SubscriptionRenewal().Renew(subscription, wallet, new SubscriptionPrices(50, 150), TenthOfFebruary);

        subscription.Status.Should().Be(SubscriptionStatus.Unpaid);
        subscription.TierAt(TenthOfFebruary).Should().BeNull();
        subscription.Periods.Should().ContainSingle();
        wallet.Balance.Should().Be(10);
    }

    [Fact]
    public void A_cancelled_subscription_ends_at_the_renewal_without_a_charge()
    {
        var (subscription, wallet) = Subscribed(SubscriptionTier.Rare, 500);
        subscription.Cancel(TenthOfJanuary.AddDays(1));

        new SubscriptionRenewal().Renew(subscription, wallet, new SubscriptionPrices(50, 150), TenthOfFebruary);

        subscription.Status.Should().Be(SubscriptionStatus.Cancelled);
        subscription.Periods.Should().ContainSingle();
        wallet.Balance.Should().Be(450);
    }

    [Fact]
    public void After_a_failed_renewal_the_buyer_can_subscribe_again()
    {
        var (subscription, wallet) = Subscribed(SubscriptionTier.Rare, 60);
        var prices = new SubscriptionPrices(50, 150);
        new SubscriptionRenewal().Renew(subscription, wallet, prices, TenthOfFebruary);
        wallet.Deposit(100, Guid.NewGuid(), TenthOfFebruary.AddDays(1));

        new SubscriptionPurchase().Subscribe(subscription, wallet, prices, SubscriptionTier.Rare, 50, TenthOfFebruary.AddDays(2));

        subscription.Status.Should().Be(SubscriptionStatus.Active);
        subscription.TierAt(TenthOfFebruary.AddDays(3)).Should().Be(SubscriptionTier.Rare);
    }

    private static (Subscription, Wallet) Subscribed(SubscriptionTier tier, int balance)
    {
        var subscription = new Subscription(Guid.NewGuid());
        var wallet = new Wallet(subscription.BuyerId);
        wallet.Deposit(balance, Guid.NewGuid(), TenthOfJanuary.AddDays(-1));
        var prices = new SubscriptionPrices(50, 150);
        new SubscriptionPurchase().Subscribe(subscription, wallet, prices, tier, prices.PriceOf(tier), TenthOfJanuary);
        return (subscription, wallet);
    }
}

using FluentAssertions;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Subscriptions;

public sealed class SubscriptionTests
{
    private static readonly DateTime TenthOfJanuary = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime TenthOfFebruary = new(2027, 2, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_cancelled_epic_from_the_10th_of_january_opens_tours_until_the_10th_of_february_and_no_longer_at_that_moment()
    {
        var subscription = Subscribed(SubscriptionTier.Epic, TenthOfJanuary);
        subscription.Cancel(TenthOfJanuary.AddDays(1));

        var opens = new[] { TenthOfFebruary.AddTicks(-1), TenthOfFebruary }.Select(subscription.OpensAllToursAt);

        opens.Should().Equal(true, false);
    }

    [Fact]
    public void A_subscription_that_was_not_cancelled_stays_valid_after_its_period_until_the_renewal_processes_it()
    {
        var subscription = Subscribed(SubscriptionTier.Epic, TenthOfJanuary);

        var tier = subscription.TierAt(TenthOfFebruary.AddHours(5));

        tier.Should().Be(SubscriptionTier.Epic);
    }

    [Theory]
    [InlineData(SubscriptionTier.Epic, true, 0)]
    [InlineData(SubscriptionTier.Rare, false, 30)]
    public void Epic_opens_every_tour_without_a_cart_discount_and_rare_gives_a_discount_without_opening_tours(
        SubscriptionTier tier, bool opensTours, int discountPercent)
    {
        var subscription = Subscribed(tier, TenthOfJanuary);
        var moment = TenthOfJanuary.AddDays(3);

        var granted = (subscription.OpensAllToursAt(moment), subscription.CartDiscountPercentAt(moment));

        granted.Should().Be((opensTours, discountPercent));
    }

    [Fact]
    public void A_buyer_with_a_valid_subscription_cannot_subscribe_again()
    {
        var subscription = Subscribed(SubscriptionTier.Rare, TenthOfJanuary);

        var subscribe = () => Subscribe(subscription, SubscriptionTier.Epic, TenthOfJanuary.AddDays(3));

        subscribe.Should().Throw<DomainException>();
        subscription.Periods.Should().ContainSingle();
    }

    [Fact]
    public void A_buyer_subscribes_again_after_the_cancelled_subscription_ended_and_the_old_period_stays()
    {
        var subscription = Subscribed(SubscriptionTier.Rare, TenthOfJanuary);
        subscription.Cancel(TenthOfJanuary.AddDays(1));

        Subscribe(subscription, SubscriptionTier.Epic, TenthOfFebruary.AddDays(2));

        subscription.Periods.Select(period => period.Tier).Should().Equal(SubscriptionTier.Rare, SubscriptionTier.Epic);
        subscription.TierAt(TenthOfFebruary.AddDays(3)).Should().Be(SubscriptionTier.Epic);
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(49, false)]
    public void A_balance_equal_to_the_price_is_enough_to_subscribe_and_one_ec_less_is_not(int balance, bool subscribed)
    {
        var subscription = new Subscription(Guid.NewGuid());
        var wallet = Funded(subscription.BuyerId, balance);

        var subscribe = () => new SubscriptionPurchase().Subscribe(
            subscription, wallet, Prices(), SubscriptionTier.Rare, 50, TenthOfJanuary);

        if (subscribed)
        {
            subscribe.Should().NotThrow();
        }
        else
        {
            subscribe.Should().Throw<DomainException>();
        }

        wallet.Balance.Should().Be(subscribed ? 0 : balance);
        (subscription.TierAt(TenthOfJanuary) is not null).Should().Be(subscribed);
    }

    [Fact]
    public void Subscribing_is_refused_when_the_seen_price_differs_from_the_current_one()
    {
        var subscription = new Subscription(Guid.NewGuid());
        var wallet = Funded(subscription.BuyerId, 500);

        var subscribe = () => new SubscriptionPurchase().Subscribe(
            subscription, wallet, Prices(), SubscriptionTier.Epic, 140, TenthOfJanuary);

        subscribe.Should().Throw<DomainException>();
        subscription.Periods.Should().BeEmpty();
        wallet.Balance.Should().Be(500);
    }

    [Fact]
    public void A_cancellation_can_be_withdrawn_while_the_period_is_valid()
    {
        var subscription = Subscribed(SubscriptionTier.Rare, TenthOfJanuary);
        subscription.Cancel(TenthOfJanuary.AddDays(1));

        subscription.Resume(TenthOfJanuary.AddDays(2));

        subscription.RenewsAs.Should().Be(SubscriptionTier.Rare);
    }

    [Fact]
    public void A_cancellation_cannot_be_withdrawn_after_the_period_ended()
    {
        var subscription = Subscribed(SubscriptionTier.Rare, TenthOfJanuary);
        subscription.Cancel(TenthOfJanuary.AddDays(1));

        var resume = () => subscription.Resume(TenthOfFebruary);

        resume.Should().Throw<DomainException>();
        subscription.RenewsAs.Should().BeNull();
    }

    [Fact]
    public void The_tier_cannot_be_changed_while_the_subscription_will_not_renew()
    {
        var subscription = Subscribed(SubscriptionTier.Rare, TenthOfJanuary);
        subscription.Cancel(TenthOfJanuary.AddDays(1));

        var change = () => subscription.ChooseNextTier(SubscriptionTier.Epic, TenthOfJanuary.AddDays(2));

        change.Should().Throw<DomainException>();
        subscription.RenewsAs.Should().BeNull();
    }

    private static Subscription Subscribed(SubscriptionTier tier, DateTime moment)
    {
        var subscription = new Subscription(Guid.NewGuid());
        Subscribe(subscription, tier, moment);
        return subscription;
    }

    private static void Subscribe(Subscription subscription, SubscriptionTier tier, DateTime moment)
    {
        var prices = Prices();
        new SubscriptionPurchase().Subscribe(
            subscription, Funded(subscription.BuyerId, 500), prices, tier, prices.PriceOf(tier), moment);
    }

    private static SubscriptionPrices Prices() => new(50, 150);

    private static Wallet Funded(Guid buyerId, int balance)
    {
        var wallet = new Wallet(buyerId);
        wallet.Deposit(balance, Guid.NewGuid(), TenthOfJanuary.AddDays(-1));
        return wallet;
    }
}

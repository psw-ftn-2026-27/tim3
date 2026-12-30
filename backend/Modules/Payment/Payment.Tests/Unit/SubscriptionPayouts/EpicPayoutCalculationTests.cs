using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.SubscriptionPayouts;

public sealed class EpicPayoutCalculationTests
{
    private static readonly DateTime TenthOfJanuary = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime AfterThePeriod = new(2027, 2, 11, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_payment_of_100_ec_over_3_tours_gives_each_tour_16_ec_and_the_platform_52_ec()
    {
        var subscription = EpicFor(100);
        var tours = Enumerable.Range(0, 3).Select(_ => TourOf(Guid.NewGuid(), 40)).ToList();
        var wallets = tours.Select(tour => new Wallet(tour.AuthorId)).ToList();

        var payout = PayOut(subscription, tours, tours, [], wallets);

        payout.Shares.Select(share => share.AmountInEc).Should().Equal(16, 16, 16);
        payout.PlatformShareInEc.Should().Be(52);
        wallets.Select(wallet => wallet.Balance).Should().Equal(16, 16, 16);
    }

    [Fact]
    public void A_period_without_tours_that_take_part_gives_the_whole_payment_to_the_platform()
    {
        var subscription = EpicFor(100);

        var payout = PayOut(subscription, [], [], [], []);

        payout.Shares.Should().BeEmpty();
        payout.PlatformShareInEc.Should().Be(100);
    }

    [Fact]
    public void A_bought_tour_the_buyers_own_tour_and_a_free_tour_do_not_take_part_and_a_tour_walked_twice_counts_once()
    {
        var subscription = EpicFor(100);
        var walked = TourOf(Guid.NewGuid(), 40);
        var bought = TourOf(Guid.NewGuid(), 40);
        var own = TourOf(subscription.BuyerId, 40);
        var free = TourOf(Guid.NewGuid(), 0);
        var wallet = new Wallet(walked.AuthorId);

        var payout = PayOut(
            subscription, [walked, walked, bought, own, free], [walked, bought, own, free], [bought.TourId], [wallet]);

        payout.Shares.Should().ContainSingle().Which.TourId.Should().Be(walked.TourId);
        wallet.Balance.Should().Be(50);
    }

    [Fact]
    public void The_same_period_cannot_be_paid_out_twice()
    {
        var subscription = EpicFor(100);
        PayOut(subscription, [], [], [], []);

        var again = () => PayOut(subscription, [], [], [], []);

        again.Should().Throw<DomainException>();
        subscription.EndedEpicPeriodsToPayOutAt(AfterThePeriod).Should().BeEmpty();
    }

    [Fact]
    public void A_period_is_paid_out_also_after_the_subscription_was_cancelled_or_could_not_renew()
    {
        var cancelled = EpicFor(100);
        cancelled.Cancel(TenthOfJanuary.AddDays(1));
        var unpaid = EpicFor(100);
        new SubscriptionRenewal().Renew(unpaid, new Wallet(unpaid.BuyerId), Prices(), AfterThePeriod);

        var periods = new[] { cancelled, unpaid }.Select(subscription => subscription.EndedEpicPeriodsToPayOutAt(AfterThePeriod));

        periods.Should().AllSatisfy(ended => ended.Should().ContainSingle());
    }

    private static SubscriptionPayout PayOut(
        Subscription subscription,
        IReadOnlyCollection<Product> walked,
        IReadOnlyCollection<Product> products,
        IReadOnlyCollection<Guid> owned,
        IReadOnlyCollection<Wallet> wallets)
    {
        var period = subscription.Periods.Single();
        return new EpicPayoutCalculation().PayOut(
            subscription, period.Id, walked.Select(tour => tour.TourId).ToList(), products, owned.ToHashSet(), wallets,
            AfterThePeriod);
    }

    private static Subscription EpicFor(int price)
    {
        var subscription = new Subscription(Guid.NewGuid());
        var wallet = new Wallet(subscription.BuyerId);
        wallet.Deposit(price, Guid.NewGuid(), TenthOfJanuary.AddDays(-1));
        new SubscriptionPurchase().Subscribe(subscription, wallet, Prices(), SubscriptionTier.Epic, price, TenthOfJanuary);
        return subscription;
    }

    private static SubscriptionPrices Prices() => new(50, 100);

    private static Product TourOf(Guid authorId, int price) => new(Guid.NewGuid(), "Walk", authorId, price);
}

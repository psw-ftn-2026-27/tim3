using Payment.Domain.Products;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

// Not part of PaymentSeed.All: seeded on top of it by the tests of the earnings. The ended Epic month of
// a subscriber who walked Epic walk is already paid out, so its author, who has no other wallet in the
// seeds, has Epic earnings. The tour exists only as a product, because the payout is made here.
internal static class EpicEarningsSeed
{
    public static readonly Guid SubscriberId = Guid.Parse("40000000-0000-0000-0000-000000000009");

    public static readonly Product EpicWalk = new(
        Guid.Parse("50000000-0000-0000-0000-000000000001"), "Epic walk", WellKnownUsers.SixthExplorer, 40);
    public static readonly Wallet SubscriberWallet;
    public static readonly Wallet AuthorWallet;
    public static readonly Subscription Epic;
    public static readonly SubscriptionPayout Payout;

    static EpicEarningsSeed()
    {
        var prices = SubscriptionPricesSeed.Current;
        // Whole seconds, because the database keeps microseconds.
        var now = DateTime.UtcNow;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        var lastMonth = now.AddMonths(-1).AddDays(-1);

        SubscriberWallet = new Wallet(SubscriberId);
        SubscriberWallet.Deposit(prices.EpicInEc, WellKnownUsers.Administrator, lastMonth.AddDays(-1));
        Epic = new Subscription(SubscriberId);
        new SubscriptionPurchase().Subscribe(Epic, SubscriberWallet, prices, SubscriptionTier.Epic, prices.EpicInEc, lastMonth);
        Epic.Cancel(lastMonth.AddDays(1));

        AuthorWallet = new Wallet(EpicWalk.AuthorId);
        Payout = new EpicPayoutCalculation().PayOut(
            Epic, Epic.Periods.Single().Id, [EpicWalk.TourId], [EpicWalk], new HashSet<Guid>(), [AuthorWallet], now);
    }

    public static object[] All => [EpicWalk, SubscriberWallet, AuthorWallet, Epic, Payout];
}

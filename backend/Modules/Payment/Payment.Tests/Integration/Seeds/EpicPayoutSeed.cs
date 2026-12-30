using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

// Not part of PaymentSeed.All: seeded on top of it, with CheckoutTourSeed and Runs in Exploration, by the
// test of the payout. The Epic month of a subscriber ended a day ago, so it waits for its payout and the
// subscription for its renewal. The subscriber walked City walk only now, after the month, so it does not
// take part. A run reaches its key points at the moment of the call, so no seed can place one in the month.
internal static class EpicPayoutSeed
{
    public static readonly Guid SubscriberId = Guid.Parse("40000000-0000-0000-0000-000000000008");

    public static readonly Wallet SubscriberWallet;
    public static readonly Subscription Epic;
    public static readonly TourExecution CityWalkAfterTheMonth;

    static EpicPayoutSeed()
    {
        var prices = SubscriptionPricesSeed.Current;
        // Whole seconds, because the database keeps microseconds.
        var now = DateTime.UtcNow;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        var lastMonth = now.AddMonths(-1).AddDays(-1);

        SubscriberWallet = new Wallet(SubscriberId);
        SubscriberWallet.Deposit(2 * prices.EpicInEc, WellKnownUsers.Administrator, lastMonth.AddDays(-1));
        Epic = new Subscription(SubscriberId);
        new SubscriptionPurchase().Subscribe(Epic, SubscriberWallet, prices, SubscriptionTier.Epic, prices.EpicInEc, lastMonth);

        CityWalkAfterTheMonth = new TourExecution(SubscriberId, CheckoutTourSeed.CityWalk.Id, new GeoLocation(45.24, 19.85));
        CityWalkAfterTheMonth.ReachKeyPoint(CheckoutTourSeed.CityWalk.KeyPoints[0].Id, false);
    }

    public static object[] All => [SubscriberWallet, Epic];

    public static object[] Runs => [CityWalkAfterTheMonth];
}

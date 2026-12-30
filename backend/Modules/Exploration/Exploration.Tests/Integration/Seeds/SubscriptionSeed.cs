using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

// A tourist who opens tours only through Epic: they own no tour and have no trial.
internal static class SubscriptionSeed
{
    public static readonly Guid EpicSubscriberId = Guid.Parse("30000000-0000-0000-0000-000000000007");

    public static readonly Subscription Epic;

    static SubscriptionSeed()
    {
        var wallet = new Wallet(EpicSubscriberId);
        wallet.Deposit(150, WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-2));
        Epic = new Subscription(EpicSubscriberId);
        new SubscriptionPurchase().Subscribe(
            Epic, wallet, new SubscriptionPrices(50, 150), SubscriptionTier.Epic, 150, DateTime.UtcNow.AddDays(-1));
    }

    public static object[] All => [Epic];
}

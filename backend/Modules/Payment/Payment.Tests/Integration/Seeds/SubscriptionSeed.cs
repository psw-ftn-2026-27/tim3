using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

// Every subscriber has a wallet of their own here, because subscribing pays from it.
// A due subscription started a month and a day ago, so its period has ended and waits for the renewal.
internal static class SubscriptionSeed
{
    public static readonly Guid BuyerWithoutSubscriptionId = Guid.Parse("40000000-0000-0000-0000-000000000001");
    public static readonly Guid RareSubscriberId = Guid.Parse("40000000-0000-0000-0000-000000000002");
    public static readonly Guid EpicSubscriberId = Guid.Parse("40000000-0000-0000-0000-000000000003");
    public static readonly Guid RareSwitchingToEpicId = Guid.Parse("40000000-0000-0000-0000-000000000004");
    public static readonly Guid DueRareSubscriberId = Guid.Parse("40000000-0000-0000-0000-000000000005");
    public static readonly Guid DueCancelledSubscriberId = Guid.Parse("40000000-0000-0000-0000-000000000006");
    public static readonly Guid DueSubscriberWithoutEcId = Guid.Parse("40000000-0000-0000-0000-000000000007");

    public static readonly Wallet BuyerWithoutSubscriptionWallet;
    public static readonly Wallet RareSubscriberWallet;
    public static readonly Wallet EpicSubscriberWallet;
    public static readonly Wallet RareSwitchingToEpicWallet;
    public static readonly Wallet DueRareSubscriberWallet;
    public static readonly Wallet DueCancelledSubscriberWallet;
    public static readonly Wallet DueSubscriberWithoutEcWallet;

    public static readonly Subscription Rare;
    public static readonly Subscription Epic;
    public static readonly Subscription RareSwitchingToEpic;
    public static readonly Subscription DueRare;
    public static readonly Subscription DueCancelled;
    public static readonly Subscription DueWithoutEc;

    static SubscriptionSeed()
    {
        var purchase = new SubscriptionPurchase();
        var prices = SubscriptionPricesSeed.Current;
        // Whole seconds, because the database keeps microseconds and the tests compare the stored ends.
        var now = DateTime.UtcNow;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        var lastMonth = now.AddMonths(-1).AddDays(-1);
        var funded = lastMonth.AddDays(-1);

        BuyerWithoutSubscriptionWallet = new Wallet(BuyerWithoutSubscriptionId);
        BuyerWithoutSubscriptionWallet.Deposit(200, WellKnownUsers.Administrator, funded);

        RareSubscriberWallet = new Wallet(RareSubscriberId);
        RareSubscriberWallet.Deposit(200, WellKnownUsers.Administrator, funded);
        Rare = new Subscription(RareSubscriberId);
        purchase.Subscribe(Rare, RareSubscriberWallet, prices, SubscriptionTier.Rare, prices.RareInEc, now.AddDays(-1));

        EpicSubscriberWallet = new Wallet(EpicSubscriberId);
        EpicSubscriberWallet.Deposit(200, WellKnownUsers.Administrator, funded);
        Epic = new Subscription(EpicSubscriberId);
        purchase.Subscribe(Epic, EpicSubscriberWallet, prices, SubscriptionTier.Epic, prices.EpicInEc, now.AddDays(-1));

        RareSwitchingToEpicWallet = new Wallet(RareSwitchingToEpicId);
        RareSwitchingToEpicWallet.Deposit(200, WellKnownUsers.Administrator, funded);
        RareSwitchingToEpic = new Subscription(RareSwitchingToEpicId);
        purchase.Subscribe(
            RareSwitchingToEpic, RareSwitchingToEpicWallet, prices, SubscriptionTier.Rare, prices.RareInEc, now.AddDays(-1));
        RareSwitchingToEpic.ChooseNextTier(SubscriptionTier.Epic, now.AddHours(-1));

        DueRareSubscriberWallet = new Wallet(DueRareSubscriberId);
        DueRareSubscriberWallet.Deposit(200, WellKnownUsers.Administrator, funded);
        DueRare = new Subscription(DueRareSubscriberId);
        purchase.Subscribe(DueRare, DueRareSubscriberWallet, prices, SubscriptionTier.Rare, prices.RareInEc, lastMonth);

        DueCancelledSubscriberWallet = new Wallet(DueCancelledSubscriberId);
        DueCancelledSubscriberWallet.Deposit(200, WellKnownUsers.Administrator, funded);
        DueCancelled = new Subscription(DueCancelledSubscriberId);
        purchase.Subscribe(DueCancelled, DueCancelledSubscriberWallet, prices, SubscriptionTier.Rare, prices.RareInEc, lastMonth);
        DueCancelled.Cancel(lastMonth.AddDays(1));

        DueSubscriberWithoutEcWallet = new Wallet(DueSubscriberWithoutEcId);
        DueSubscriberWithoutEcWallet.Deposit(prices.RareInEc, WellKnownUsers.Administrator, funded);
        DueWithoutEc = new Subscription(DueSubscriberWithoutEcId);
        purchase.Subscribe(DueWithoutEc, DueSubscriberWithoutEcWallet, prices, SubscriptionTier.Rare, prices.RareInEc, lastMonth);
    }

    // Only these two subscribe or buy in a test, which requires a confirmed account.
    public static Guid[] BuyerIdsWithAccounts => [BuyerWithoutSubscriptionId, RareSubscriberId];

    public static object[] All =>
    [
        BuyerWithoutSubscriptionWallet, RareSubscriberWallet, EpicSubscriberWallet, RareSwitchingToEpicWallet,
        DueRareSubscriberWallet, DueCancelledSubscriberWallet, DueSubscriberWithoutEcWallet,
        Rare, Epic, RareSwitchingToEpic, DueRare, DueCancelled, DueWithoutEc
    ];
}

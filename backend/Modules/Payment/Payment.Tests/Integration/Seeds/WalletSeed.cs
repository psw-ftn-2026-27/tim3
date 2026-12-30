using Payment.Domain.Wallets;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class WalletSeed
{
    public static readonly Wallet EmptyExplorerWallet;
    public static readonly Wallet ExplorerWalletWithReversal;
    public static readonly Wallet ExplorerWalletWithDeposit;
    public static readonly Wallet DemoExplorerWalletWithDeposit;
    public static readonly Wallet CouponBuyerWalletWithDeposit;
    public static readonly Wallet GiftCardBuyerWalletWithDeposit;
    public static readonly Wallet ExpiredGiftCardBuyerWalletWithDeposit;
    public static readonly Wallet UnfundedGiftCardBuyerWalletWithDeposit;
    public static readonly Wallet TrialBuyerWalletWithDeposit;
    public static readonly Wallet UnconfirmedBuyerWalletWithDeposit;
    public static readonly Wallet SummitBuyerWallet;
    public static readonly Wallet SecondSummitBuyerWallet;

    public static readonly Wallet[] All;

    static WalletSeed()
    {
        EmptyExplorerWallet = new Wallet(WellKnownUsers.Explorer);
        ExplorerWalletWithReversal = new Wallet(WellKnownUsers.SecondExplorer);
        var historyStart = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        ExplorerWalletWithReversal.Deposit(100, WellKnownUsers.Administrator, historyStart);
        var originalDeposit = ExplorerWalletWithReversal.Transactions.Single();
        ExplorerWalletWithReversal.Deposit(100, WellKnownUsers.Administrator, historyStart.AddMinutes(10));
        ExplorerWalletWithReversal.ReverseDeposit(originalDeposit.Id, WellKnownUsers.Administrator, historyStart.AddHours(1));
        ExplorerWalletWithDeposit = new Wallet(WellKnownUsers.FourthExplorer);
        ExplorerWalletWithDeposit.Deposit(40, WellKnownUsers.Administrator, DateTime.UtcNow.AddHours(-1));

        // Identity seeds explorer1 in the Development test host.
        DemoExplorerWalletWithDeposit = new Wallet(Guid.Parse("20000000-0000-0000-0000-000000000001"));
        DemoExplorerWalletWithDeposit.Deposit(60, WellKnownUsers.Administrator, historyStart);

        CouponBuyerWalletWithDeposit = new Wallet(WellKnownUsers.FifthExplorer);
        CouponBuyerWalletWithDeposit.Deposit(40, WellKnownUsers.Administrator, historyStart);

        GiftCardBuyerWalletWithDeposit = new Wallet(WellKnownUsers.SeventhExplorer);
        GiftCardBuyerWalletWithDeposit.Deposit(20, WellKnownUsers.Administrator, historyStart);
        ExpiredGiftCardBuyerWalletWithDeposit = new Wallet(WellKnownUsers.EighthExplorer);
        ExpiredGiftCardBuyerWalletWithDeposit.Deposit(40, WellKnownUsers.Administrator, historyStart);
        UnfundedGiftCardBuyerWalletWithDeposit = new Wallet(WellKnownUsers.NinthExplorer);
        UnfundedGiftCardBuyerWalletWithDeposit.Deposit(10, WellKnownUsers.Administrator, historyStart);
        TrialBuyerWalletWithDeposit = new Wallet(TrialSeed.BuyerTryingRiverWalkId);
        TrialBuyerWalletWithDeposit.Deposit(40, WellKnownUsers.Administrator, historyStart);
        UnconfirmedBuyerWalletWithDeposit = new Wallet(WellKnownUsers.UnconfirmedExplorer);
        UnconfirmedBuyerWalletWithDeposit.Deposit(100, WellKnownUsers.Administrator, historyStart);

        SummitBuyerWallet = new Wallet(WellKnownUsers.SeventhExplorer);
        SummitBuyerWallet.Deposit(100, WellKnownUsers.Administrator, DateTime.UtcNow.AddHours(-1));
        SecondSummitBuyerWallet = new Wallet(WellKnownUsers.NinthExplorer);
        SecondSummitBuyerWallet.Deposit(100, WellKnownUsers.Administrator, DateTime.UtcNow.AddHours(-1));

        All =
        [
            EmptyExplorerWallet, ExplorerWalletWithReversal, ExplorerWalletWithDeposit, DemoExplorerWalletWithDeposit,
            CouponBuyerWalletWithDeposit, GiftCardBuyerWalletWithDeposit, ExpiredGiftCardBuyerWalletWithDeposit,
            UnfundedGiftCardBuyerWalletWithDeposit, TrialBuyerWalletWithDeposit, UnconfirmedBuyerWalletWithDeposit
        ];
    }
}

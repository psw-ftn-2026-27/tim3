using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Wallets;
using Payment.Domain.Sales;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.OwnWallet;

public class OwnWalletQueryTests : BaseIntegrationTest
{
    public OwnWalletQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_can_see_their_empty_wallet()
    {
        var expected = WalletSeed.EmptyExplorerWallet;
        var client = Factory.CreateClientFor(expected.UserId, "explorer");

        var wallet = await client.GetFromJsonAsync<WalletDto>("/api/payment/wallet/me", JsonOptions);

        wallet!.Balance.Should().Be(expected.Balance);
        wallet.Transactions.Items.Should().BeEmpty();
        wallet.Transactions.TotalCount.Should().Be(expected.Transactions.Count);
    }

    [Fact]
    public async Task Explorer_can_see_a_reversal_in_their_wallet_history()
    {
        var expected = WalletSeed.ExplorerWalletWithReversal;
        var reversal = expected.Transactions.Single(transaction => transaction.Kind == WalletTransactionKind.Reversal);
        var client = Factory.CreateClientFor(expected.UserId, "explorer");

        var wallet = await client.GetFromJsonAsync<WalletDto>("/api/payment/wallet/me", JsonOptions);

        wallet!.Balance.Should().Be(expected.Balance);
        wallet.Transactions.Items.Should().ContainSingle(transaction => transaction.Id == reversal.Id)
            .Which.Should().Be(new WalletTransactionDto(reversal.Id, reversal.Amount, reversal.OccurredAt, WalletTransactionKind.Reversal));
        wallet.Transactions.Items.Should().ContainSingle(transaction => transaction.IsReversed)
            .Which.Id.Should().Be(reversal.OriginalDepositId!.Value);
    }

    [Fact]
    public async Task Author_sees_the_earnings_from_a_tour_and_a_bundle_with_the_name_and_the_paid_amount()
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. BundleSeed.All, .. BundleSeed.Offers, .. SaleEarningsSeed.All]);
        var author = SaleEarningsSeed.AuthorWallet;
        var tourSale = SaleEarningsSeed.CityWalkPurchase.Sales.Single();
        var bundleSale = SaleEarningsSeed.BundlePurchase.Sales.Single();
        var client = Factory.CreateClientFor(author.UserId, "explorer");

        var wallet = await client.GetFromJsonAsync<WalletDto>("/api/payment/wallet/me", JsonOptions);

        wallet!.Balance.Should().Be(author.Balance);
        wallet.Transactions.Items.Select(row => new
        {
            row.Kind, row.Amount, row.TourId, row.BundleId, row.ProductName, row.PaidInEc, row.AuthorSharePercent
        }).Should().BeEquivalentTo(new[]
        {
            new
            {
                Kind = WalletTransactionKind.SaleEarnings, Amount = tourSale.Split.AuthorShareInEc,
                TourId = (Guid?)ProductSeed.CityWalk.TourId, BundleId = (Guid?)null,
                ProductName = (string?)ProductSeed.CityWalk.Name, PaidInEc = (int?)tourSale.Split.PaidInEc,
                AuthorSharePercent = (int?)RevenueSplit.AuthorSharePercent
            },
            new
            {
                Kind = WalletTransactionKind.SaleEarnings, Amount = bundleSale.Split.AuthorShareInEc,
                TourId = (Guid?)null, BundleId = BundleSeed.MuseumAndFreeOffer.BundleId,
                ProductName = (string?)BundleSeed.MuseumAndFreeOffer.Name, PaidInEc = (int?)bundleSale.Split.PaidInEc,
                AuthorSharePercent = (int?)RevenueSplit.AuthorSharePercent
            }
        });
    }

    [Fact]
    public async Task A_subscriber_sees_the_subscription_payment_with_its_tier()
    {
        var wallet = SubscriptionSeed.RareSubscriberWallet;
        var payment = wallet.Transactions.Single(row => row.Kind == WalletTransactionKind.SubscriptionPayment);
        var client = Factory.CreateClientFor(wallet.UserId, "explorer");

        var dto = await client.GetFromJsonAsync<WalletDto>("/api/payment/wallet/me", JsonOptions);

        var row = dto!.Transactions.Items.Should().ContainSingle(row => row.Id == payment.Id).Which;
        row.Amount.Should().Be(payment.Amount);
        row.SubscriptionTier.Should().Be(SubscriptionTier.Rare);
    }

    [Fact]
    public async Task Author_sees_the_epic_earnings_with_the_name_of_the_tour_and_the_month()
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. EpicEarningsSeed.All]);
        var payout = EpicEarningsSeed.Payout;
        var client = Factory.CreateClientFor(EpicEarningsSeed.AuthorWallet.UserId, "explorer");

        var wallet = await client.GetFromJsonAsync<WalletDto>("/api/payment/wallet/me", JsonOptions);

        var row = wallet!.Transactions.Items.Should().ContainSingle().Which;
        row.Kind.Should().Be(WalletTransactionKind.SubscriptionEarnings);
        row.Amount.Should().Be(payout.Shares.Single().AmountInEc);
        row.ProductName.Should().Be(EpicEarningsSeed.EpicWalk.Name);
        (row.PeriodStartsAt, row.PeriodEndsAt).Should().Be((payout.PeriodStartsAt, payout.PeriodEndsAt));
        (row.PaidInEc, row.PayoutTourCount).Should().Be((payout.PaidInEc, 1));
    }

    [Fact]
    public async Task Explorer_without_a_wallet_sees_zero_balance_and_empty_history()
    {
        var demoExplorerWithoutWalletId = Guid.Parse("20000000-0000-0000-0000-000000000002");
        var client = Factory.CreateClientFor(demoExplorerWithoutWalletId, "explorer");

        var wallet = await client.GetFromJsonAsync<WalletDto>("/api/payment/wallet/me", JsonOptions);

        wallet!.Balance.Should().Be(0);
        wallet.Transactions.Items.Should().BeEmpty();
        wallet.Transactions.TotalCount.Should().Be(wallet.Transactions.Items.Count);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_see_a_wallet()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/wallet/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

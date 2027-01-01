using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.TourSubscription;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.TourSubscription;

public sealed class TourSubscriptionCommandTests : BaseIntegrationTest
{
    private const string SubscriptionUrl = "/api/payment/subscription";

    public TourSubscriptionCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Subscribing_stores_the_period_and_a_payment_with_the_tier_and_lowers_the_balance()
    {
        var wallet = SubscriptionSeed.BuyerWithoutSubscriptionWallet;
        var price = SubscriptionPricesSeed.Current.EpicInEc;
        using var client = Factory.CreateClientFor(wallet.UserId, "explorer");

        var response = await client.PostAsJsonAsync(SubscriptionUrl, new SubscribeDto(SubscriptionTier.Epic, price), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var subscription = await context.Subscriptions.Include(row => row.Periods).SingleAsync(row => row.BuyerId == wallet.UserId);
        var period = subscription.Periods.Should().ContainSingle().Which;
        period.Tier.Should().Be(SubscriptionTier.Epic);
        period.PaidInEc.Should().Be(price);
        var savedWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - price);
        var payment = savedWallet.Transactions.Should().ContainSingle(row => row.Kind == WalletTransactionKind.SubscriptionPayment).Which;
        payment.Amount.Should().Be(-price);
        payment.SubscriptionTier.Should().Be(SubscriptionTier.Epic);
    }

    [Fact]
    public async Task Without_enough_ec_neither_a_subscription_nor_a_payment_is_stored()
    {
        var wallet = WalletSeed.EmptyExplorerWallet;
        using var client = Factory.CreateClientFor(wallet.UserId, "explorer");

        var response = await client.PostAsJsonAsync(
            SubscriptionUrl, new SubscribeDto(SubscriptionTier.Rare, SubscriptionPricesSeed.Current.RareInEc), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AssertNoSubscriptionAsync(wallet);
    }

    [Fact]
    public async Task A_buyer_with_an_unconfirmed_address_cannot_subscribe()
    {
        var wallet = WalletSeed.UnconfirmedBuyerWalletWithDeposit;
        using var client = Factory.CreateClientFor(wallet.UserId, "explorer");

        var response = await client.PostAsJsonAsync(
            SubscriptionUrl, new SubscribeDto(SubscriptionTier.Rare, SubscriptionPricesSeed.Current.RareInEc), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AssertNoSubscriptionAsync(wallet);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_subscribe(string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        var response = await client.PostAsJsonAsync(
            SubscriptionUrl, new SubscribeDto(SubscriptionTier.Rare, SubscriptionPricesSeed.Current.RareInEc), JsonOptions);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task A_cancellation_is_stored_and_the_subscription_no_longer_renews()
    {
        var subscription = SubscriptionSeed.Rare;
        using var client = Factory.CreateClientFor(subscription.BuyerId, "explorer");

        var response = await client.PostAsync($"{SubscriptionUrl}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var saved = await context.Subscriptions.SingleAsync(row => row.Id == subscription.Id);
        saved.RenewsAs.Should().BeNull();
    }

    [Fact]
    public async Task A_buyer_without_a_valid_subscription_cannot_cancel()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{SubscriptionUrl}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Subscriptions.AnyAsync(row => row.BuyerId == WellKnownUsers.Explorer)).Should().BeFalse();
    }

    private async Task AssertNoSubscriptionAsync(Wallet wallet)
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Subscriptions.AnyAsync(row => row.BuyerId == wallet.UserId)).Should().BeFalse();
        var savedWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance);
        savedWallet.Transactions.Should().BeEquivalentTo(wallet.Transactions);
    }
}

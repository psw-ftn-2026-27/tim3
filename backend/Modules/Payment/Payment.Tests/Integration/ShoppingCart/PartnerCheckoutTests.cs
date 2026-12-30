using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Payment.Application.ShoppingCart;
using Payment.Domain.GiftCards;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.ShoppingCart;

public sealed class PartnerCheckoutTests : BaseIntegrationTest
{
    private const string CheckoutUrl = "/api/payment/cart/checkout";

    public PartnerCheckoutTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>([CheckoutTourSeed.SummitWalk]);
        Factory.Reseed<PaymentDbContext>(
        [
            ProductSeed.SummitWalk, PartnerCollectionSeed.PublishedSummit, PartnerCampaignSeed.ActiveSummit,
            ShoppingCartSeed.ReferredSummitCart, ShoppingCartSeed.SecondReferredSummitCart,
            GiftCardSeed.SummitBuyerCard, GiftCardSeed.SecondSummitBuyerCard, CouponSeed.SummitCoupon,
            WalletSeed.SummitBuyerWallet, WalletSeed.SecondSummitBuyerWallet, WalletSeed.EmptyExplorerWallet
        ]);
    }

    [Fact]
    public async Task A_coupon_reduces_the_commission_base_and_a_gift_card_pays_part_of_it()
    {
        var cart = ShoppingCartSeed.ReferredSummitCart;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await SeenCheckoutAsync(client);

        var response = await client.PostAsJsonAsync(CheckoutUrl, quote);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var db = Factory.CreateContext<PaymentDbContext>();
        await AssertCompletedCheckoutAsync(db, cart, WalletSeed.SummitBuyerWallet, GiftCardSeed.SummitBuyerCard);
        await AssertSingleCommissionAsync(db, cart.UserId);
    }

    [Fact]
    public async Task Simultaneous_requests_for_the_same_cart_charge_and_pay_commission_once()
    {
        var cart = ShoppingCartSeed.ReferredSummitCart;
        using var firstClient = Factory.CreateClientFor(cart.UserId, "explorer");
        using var secondClient = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await SeenCheckoutAsync(firstClient);

        var responses = await Task.WhenAll(
            firstClient.PostAsJsonAsync(CheckoutUrl, quote), secondClient.PostAsJsonAsync(CheckoutUrl, quote));

        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.NoContent, HttpStatusCode.BadRequest]);
        using var db = Factory.CreateContext<PaymentDbContext>();
        await AssertCompletedCheckoutAsync(db, cart, WalletSeed.SummitBuyerWallet, GiftCardSeed.SummitBuyerCard);
        await AssertSingleCommissionAsync(db, cart.UserId);
    }

    [Fact]
    public async Task Two_buyers_with_the_same_partner_cannot_both_pay_against_one_wallet_version()
    {
        var firstCart = ShoppingCartSeed.ReferredSummitCart;
        var secondCart = ShoppingCartSeed.SecondReferredSummitCart;
        using var firstClient = Factory.CreateClientFor(firstCart.UserId, "explorer");
        using var secondClient = Factory.CreateClientFor(secondCart.UserId, "explorer");
        var firstQuote = await SeenCheckoutAsync(firstClient);
        var secondQuote = await SeenCheckoutAsync(secondClient);
        using var db = Factory.CreateContext<PaymentDbContext>();
        await using var connection = new NpgsqlConnection(db.Database.GetDbConnection().ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var holdWalletWrites = new NpgsqlCommand(
            """LOCK TABLE payment."Wallets" IN SHARE MODE""", connection, transaction);
        await holdWalletWrites.ExecuteNonQueryAsync();

        var pending = Task.WhenAll(
            firstClient.PostAsJsonAsync(CheckoutUrl, firstQuote), secondClient.PostAsJsonAsync(CheckoutUrl, secondQuote));
        var bothBlocked = await BothCheckoutsReachedWalletWriteAsync(connection, transaction);
        await transaction.RollbackAsync();
        var responses = await pending;

        bothBlocked.Should().BeTrue("both buyers loaded the same partner wallet version before attempting to save");
        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.NoContent, HttpStatusCode.BadRequest]);
        using var saved = Factory.CreateContext<PaymentDbContext>();
        var attempts = new[]
        {
            (Cart: firstCart, Wallet: WalletSeed.SummitBuyerWallet, Card: GiftCardSeed.SummitBuyerCard),
            (Cart: secondCart, Wallet: WalletSeed.SecondSummitBuyerWallet, Card: GiftCardSeed.SecondSummitBuyerCard)
        };
        var winnerIndex = responses[0].IsSuccessStatusCode ? 0 : 1;
        var problem = await responses[1 - winnerIndex].Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        problem!.Title.Should().Be("The wallet changed while you were editing it. Refresh and try again.");
        var winner = attempts[winnerIndex];
        var rejected = attempts[1 - winnerIndex];
        await AssertCompletedCheckoutAsync(saved, winner.Cart, winner.Wallet, winner.Card);
        await AssertSingleCommissionAsync(saved, winner.Cart.UserId);
        await AssertCheckoutUnchangedAsync(saved, rejected.Cart, rejected.Wallet, rejected.Card);
    }

    [Fact]
    public async Task A_new_active_campaign_does_not_take_over_an_expired_referral()
    {
        var cart = ShoppingCartSeed.ExpiredSummitReferralCart;
        var wallet = WalletSeed.SummitBuyerWallet;
        Factory.Reseed<PaymentDbContext>(
        [
            ProductSeed.SummitWalk, PartnerCollectionSeed.PublishedSummit, PartnerCampaignSeed.ExpiredSummit,
            PartnerCampaignSeed.ReplacementSummit, cart, wallet, WalletSeed.EmptyExplorerWallet
        ]);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await SeenCheckoutAsync(client);

        var response = await client.PostAsJsonAsync(CheckoutUrl, quote);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var db = Factory.CreateContext<PaymentDbContext>();
        var savedWallet = await ReadWalletAsync(db, wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - ProductSeed.SummitWalk.PriceInEc);
        var token = await db.TourPurchaseTokens.SingleAsync(row => row.BuyerId == cart.UserId);
        token.TourId.Should().Be(ProductSeed.SummitWalk.TourId);
        (await db.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).Items.Should().BeEmpty();
        (await db.PartnerSales.AnyAsync()).Should().BeFalse();
        var partnerWallet = await ReadWalletAsync(db, WalletSeed.EmptyExplorerWallet.Id);
        partnerWallet.Transactions.Should().BeEmpty();
    }

    [Fact]
    public async Task An_unconfirmed_buyer_cannot_charge_the_cart_or_earn_a_commission_for_the_partner()
    {
        var cart = ShoppingCartSeed.UnconfirmedReferredSummitCart;
        var wallet = WalletSeed.UnconfirmedBuyerWalletWithDeposit;
        Factory.Reseed<PaymentDbContext>(
        [
            ProductSeed.SummitWalk, PartnerCollectionSeed.PublishedSummit, PartnerCampaignSeed.ActiveSummit,
            cart, wallet, WalletSeed.EmptyExplorerWallet
        ]);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await SeenCheckoutAsync(client);

        var response = await client.PostAsJsonAsync(CheckoutUrl, quote);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var db = Factory.CreateContext<PaymentDbContext>();
        await AssertCheckoutUnchangedAsync(db, cart, wallet);
        var partnerWallet = await ReadWalletAsync(db, WalletSeed.EmptyExplorerWallet.Id);
        partnerWallet.Transactions.Should().BeEmpty();
    }

    private static async Task<CheckoutDto> SeenCheckoutAsync(HttpClient client)
    {
        var quote = await client.GetFromJsonAsync<ShoppingCartDto>("/api/payment/cart", JsonOptions);
        return new CheckoutDto(quote!.TotalFromWalletInEc, quote.Confirmation);
    }

    private static async Task AssertCompletedCheckoutAsync(PaymentDbContext db, Cart cart, Wallet wallet, GiftCard giftCard)
    {
        var product = ProductSeed.SummitWalk;
        var savedWallet = await ReadWalletAsync(db, wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - 50);
        var charge = savedWallet.Transactions.Should().ContainSingle(row => row.Kind == WalletTransactionKind.Purchase).Which;
        charge.Amount.Should().Be(-50);
        charge.DiscountInEc.Should().Be(20);
        charge.GiftCardInEc.Should().Be(30);
        charge.TourId.Should().Be(product.TourId);
        var savedGiftCard = await db.GiftCards.SingleAsync(row => row.Id == giftCard.Id);
        savedGiftCard.StatusAt(DateTime.UtcNow).Should().Be(GiftCardStatus.Redeemed);
        var savedCart = await db.ShoppingCarts.SingleAsync(row => row.Id == cart.Id);
        savedCart.Items.Should().BeEmpty();
        savedCart.CouponIds.Should().BeEmpty();
        savedCart.GiftCardId.Should().BeNull();
    }

    private static async Task AssertSingleCommissionAsync(PaymentDbContext db, Guid buyerId)
    {
        var product = ProductSeed.SummitWalk;
        var collection = PartnerCollectionSeed.PublishedSummit;
        var token = await db.TourPurchaseTokens.SingleAsync(row => row.BuyerId == buyerId);
        token.TourId.Should().Be(product.TourId);
        token.CouponId.Should().Be(CouponSeed.SummitCoupon.Id);
        var sale = await db.PartnerSales.SingleAsync();
        sale.PurchaseTokenId.Should().Be(token.Id);
        sale.BuyerId.Should().Be(buyerId);
        sale.PurchasedAt.Should().Be(token.PurchasedAt);
        sale.PartnerId.Should().Be(collection.PartnerId);
        sale.CollectionId.Should().Be(collection.Id);
        sale.CampaignId.Should().Be(PartnerCampaignSeed.ActiveSummit.Id);
        sale.AuthorId.Should().Be(product.AuthorId);
        sale.ProductId.Should().Be(product.Id);
        sale.TourId.Should().Be(product.TourId);
        sale.FinalPriceInEc.Should().Be(80);
        sale.CommissionInEc.Should().Be(12);
        var partnerWallet = await ReadWalletAsync(db, WalletSeed.EmptyExplorerWallet.Id);
        partnerWallet.Balance.Should().Be(WalletSeed.EmptyExplorerWallet.Balance + 12);
        var credit = partnerWallet.Transactions.Should().ContainSingle().Which;
        credit.Kind.Should().Be(WalletTransactionKind.PartnerCommission);
        credit.Amount.Should().Be(12);
        credit.PartnerSaleId.Should().Be(sale.Id);
        credit.OccurredAt.Should().Be(sale.PurchasedAt);
        var authorSale = await db.Sales.SingleAsync(row => row.ProductId == product.Id);
        authorSale.Split.PartnerCommissionInEc.Should().Be(12);
        authorSale.Split.AuthorShareInEc.Should().Be(56);
        (authorSale.Split.AuthorShareInEc + sale.CommissionInEc + authorSale.Split.PlatformShareInEc)
            .Should().Be(sale.FinalPriceInEc);
        (await db.Wallets.SingleAsync(row => row.UserId == product.AuthorId)).Balance.Should().Be(56);
    }

    private static async Task AssertCheckoutUnchangedAsync(PaymentDbContext db, Cart cart, Wallet wallet, GiftCard? giftCard = null)
    {
        var savedCart = await db.ShoppingCarts.SingleAsync(row => row.Id == cart.Id);
        savedCart.Items.Should().BeEquivalentTo(cart.Items);
        savedCart.CouponIds.Should().Equal(cart.CouponIds);
        savedCart.GiftCardId.Should().Be(cart.GiftCardId);
        var savedWallet = await ReadWalletAsync(db, wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance);
        savedWallet.Transactions.Select(row => new { row.Id, row.Amount, row.Kind }).Should().BeEquivalentTo(
            wallet.Transactions.Select(row => new { row.Id, row.Amount, row.Kind }));
        (await db.TourPurchaseTokens.AnyAsync(row => row.BuyerId == cart.UserId)).Should().BeFalse();
        (await db.PartnerSales.AnyAsync(row => row.BuyerId == cart.UserId)).Should().BeFalse();
        if (giftCard is not null)
        {
            var savedGiftCard = await db.GiftCards.SingleAsync(row => row.Id == giftCard.Id);
            savedGiftCard.StatusAt(DateTime.UtcNow).Should().Be(GiftCardStatus.Valid);
        }
    }

    private static Task<Wallet> ReadWalletAsync(PaymentDbContext db, Guid walletId) =>
        db.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == walletId);

    private static async Task<bool> BothCheckoutsReachedWalletWriteAsync(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        await using var waitingWriters = new NpgsqlCommand(
            """
            SELECT count(*)
            FROM pg_locks
            WHERE relation = 'payment."Wallets"'::regclass
              AND database = (SELECT oid FROM pg_database WHERE datname = current_database())
              AND mode = 'RowExclusiveLock'
              AND NOT granted
            """, connection, transaction);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            if (await waitingWriters.ExecuteScalarAsync() is 2L)
            {
                return true;
            }

            await Task.Delay(25);
        }

        return false;
    }
}

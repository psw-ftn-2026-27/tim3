using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.ShoppingCart;
using Payment.Domain.GiftCards;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.ShoppingCart;

public sealed class ShoppingCartCheckoutTests : BaseIntegrationTest
{
    private const string CheckoutUrl = "/api/payment/cart/checkout";

    public ShoppingCartCheckoutTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task Buying_paid_and_free_tours_persists_every_effect()
    {
        var cart = ShoppingCartSeed.FundedCheckoutCart;
        var wallet = WalletSeed.ExplorerWalletWithDeposit;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedCart = await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id);
        savedCart.Items.Should().BeEmpty();
        var savedWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - (int)cart.TotalInEc);
        savedWallet.Transactions.Should().Contain(wallet.Transactions.Single());
        var purchases = savedWallet.Transactions.Where(row => row.Kind == WalletTransactionKind.Purchase).ToList();
        purchases.Select(row => new { row.TourId, row.Amount }).Should().BeEquivalentTo(
            cart.Items.Select(item => new { TourId = (Guid?)item.TourId, Amount = -item.PriceInEc }));
        var tokens = await context.TourPurchaseTokens.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        tokens.Select(row => row.TourId).Should().BeEquivalentTo(cart.Items.Select(item => item.TourId));
        tokens.Should().OnlyContain(token =>
            purchases.Any(row => row.TourId == token.TourId && row.OccurredAt == token.PurchasedAt));

    }

    [Fact]
    public async Task Buying_a_tour_of_an_author_without_a_wallet_stores_the_sale_and_a_new_wallet_with_the_earnings()
    {
        var cart = ShoppingCartSeed.FundedCheckoutCart;
        var sold = ProductSeed.CityWalk;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var sale = await context.Sales.SingleAsync(row => row.BuyerId == cart.UserId);
        sale.ProductId.Should().Be(sold.Id);
        sale.AuthorId.Should().Be(sold.AuthorId);
        sale.Split.PaidInEc.Should().Be(sold.PriceInEc);
        var authorWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.UserId == sold.AuthorId);
        authorWallet.Balance.Should().Be(sale.Split.AuthorShareInEc);
        var earnings = authorWallet.Transactions.Should().ContainSingle().Which;
        earnings.Kind.Should().Be(WalletTransactionKind.SaleEarnings);
        earnings.Amount.Should().Be(sale.Split.AuthorShareInEc);
        earnings.SaleId.Should().Be(sale.Id);
    }

    [Fact]
    public async Task Buying_a_tour_of_an_author_with_a_wallet_adds_the_earnings_and_keeps_the_earlier_history()
    {
        var cart = ShoppingCartSeed.CartWithTriedRiverWalk;
        var sold = ProductSeed.OtherAuthorRiverWalk;
        var authorWallet = WalletSeed.ExplorerWalletWithDeposit;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var sale = await context.Sales.SingleAsync(row => row.BuyerId == cart.UserId);
        sale.ProductId.Should().Be(sold.Id);
        var savedWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == authorWallet.Id);
        savedWallet.Balance.Should().Be(authorWallet.Balance + sale.Split.AuthorShareInEc);
        savedWallet.Transactions.Should().Contain(authorWallet.Transactions);
        savedWallet.Transactions.Should().ContainSingle(row => row.Kind == WalletTransactionKind.SaleEarnings)
            .Which.SaleId.Should().Be(sale.Id);
    }

    [Fact]
    public async Task A_rare_subscriber_pays_30_percent_less_for_the_tour_in_the_cart()
    {
        var cart = ShoppingCartSeed.RareSubscriberCart;
        var wallet = SubscriptionSeed.RareSubscriberWallet;
        var tour = ProductSeed.CityWalk;
        var discount = tour.PriceInEc * 30 / 100;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, tour.PriceInEc - discount));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - tour.PriceInEc + discount);
        var purchase = savedWallet.Transactions.Should().ContainSingle(row => row.Kind == WalletTransactionKind.Purchase).Which;
        purchase.SubscriptionDiscountInEc.Should().Be(discount);
    }

    [Fact]
    public async Task A_free_purchase_without_a_wallet_records_zero_and_grants_ownership()
    {
        var cart = ShoppingCartSeed.FreeCheckoutCart;
        var product = ProductSeed.FreeWalk;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var wallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.UserId == cart.UserId);
        wallet.Balance.Should().Be(0);
        var purchase = wallet.Transactions.Should().ContainSingle().Which;
        purchase.Kind.Should().Be(WalletTransactionKind.Purchase);
        purchase.Amount.Should().Be(0);
        purchase.TourId.Should().Be(product.TourId);
        var token = await context.TourPurchaseTokens.SingleAsync(row => row.BuyerId == cart.UserId);
        token.TourId.Should().Be(product.TourId);
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unfunded_purchase_leaves_the_database_intact(bool hasWallet)
    {
        var cart = hasWallet ? ShoppingCartSeed.ExplorerCart : ShoppingCartSeed.OtherExplorerCart;
        var wallet = hasWallet ? WalletSeed.EmptyExplorerWallet : null;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        await AssertRejectedAsync(response);
        await AssertCheckoutUnchangedAsync(cart, wallet);
    }

    [Fact]
    public async Task A_tour_the_buyer_already_owns_cannot_be_purchased_again()
    {
        var cart = ShoppingCartSeed.AlreadyPurchasedCart;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        await AssertRejectedAsync(response);
        await AssertCheckoutUnchangedAsync(cart, WalletSeed.ExplorerWalletWithReversal);
    }

    [Fact]
    public async Task Buyer_with_an_unconfirmed_address_cannot_buy_what_is_in_the_cart()
    {
        var cart = ShoppingCartSeed.UnconfirmedBuyerCart;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        await AssertRejectedAsync(response);
        await AssertCheckoutUnchangedAsync(cart, WalletSeed.UnconfirmedBuyerWalletWithDeposit);
    }

    [Fact]
    public async Task One_archived_tour_blocks_the_entire_purchase()
    {
        var cart = ShoppingCartSeed.ArchivedCheckoutCart;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        await AssertRejectedAsync(response);
        await AssertCheckoutUnchangedAsync(cart, WalletSeed.DemoExplorerWalletWithDeposit);
    }

    [Fact]
    public async Task Buying_with_a_coupon_charges_the_discounted_total_and_records_the_coupon_and_discount()
    {
        var cart = ShoppingCartSeed.CartWithWinningAndLosingCoupon;
        var wallet = WalletSeed.CouponBuyerWalletWithDeposit;
        var discounted = ProductSeed.CityWalk;
        var coupon = CouponSeed.AuthorGeneralCoupon;
        var discount = discounted.PriceInEc * coupon.DiscountPercent / 100;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc - discount));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - (int)cart.TotalInEc + discount);
        savedWallet.Transactions.Where(row => row.Kind == WalletTransactionKind.Purchase)
            .Select(row => new { row.TourId, row.Amount, row.DiscountInEc })
            .Should().BeEquivalentTo(cart.Items.Select(item => item.TourId == discounted.TourId
                ? new { TourId = (Guid?)item.TourId, Amount = -(item.PriceInEc - discount), DiscountInEc = discount }
                : new { TourId = (Guid?)item.TourId, Amount = -item.PriceInEc, DiscountInEc = 0 }));
        var tokens = await context.TourPurchaseTokens.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        tokens.Select(row => new { row.TourId, row.CouponId, row.DiscountInEc }).Should().BeEquivalentTo(
            cart.Items.Select(item => item.TourId == discounted.TourId
                ? new { item.TourId, CouponId = (Guid?)coupon.Id, DiscountInEc = discount }
                : new { item.TourId, CouponId = (Guid?)null, DiscountInEc = 0 }));
        var savedCart = await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id);
        savedCart.Items.Should().BeEmpty();
        savedCart.CouponIds.Should().BeEmpty();
    }

    [Fact]
    public async Task A_purchase_with_a_total_that_no_longer_matches_leaves_the_database_intact()
    {
        var cart = ShoppingCartSeed.CartWithWinningAndLosingCoupon;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        await AssertRejectedAsync(response);
        await AssertCheckoutUnchangedAsync(cart, WalletSeed.CouponBuyerWalletWithDeposit);
    }

    [Fact]
    public async Task Buying_with_a_gift_card_charges_only_the_rest_spends_the_card_and_records_its_part()
    {
        var cart = ShoppingCartSeed.CartWithGiftCard;
        var wallet = WalletSeed.GiftCardBuyerWalletWithDeposit;
        var giftCard = GiftCardSeed.CardInGiftCardBuyerCart;
        var coveredInFull = ProductSeed.CityWalk;
        var coveredInPart = ProductSeed.MuseumWalk;
        var partOfSecond = giftCard.Amount - coveredInFull.PriceInEc;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc - giftCard.Amount));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedWallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.Id == wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - (int)cart.TotalInEc + giftCard.Amount);
        savedWallet.Transactions.Where(row => row.Kind == WalletTransactionKind.Purchase)
            .Select(row => new { row.TourId, row.Amount, row.GiftCardInEc })
            .Should().BeEquivalentTo(new[]
            {
                new { TourId = (Guid?)coveredInFull.TourId, Amount = 0, GiftCardInEc = coveredInFull.PriceInEc },
                new
                {
                    TourId = (Guid?)coveredInPart.TourId,
                    Amount = -(coveredInPart.PriceInEc - partOfSecond),
                    GiftCardInEc = partOfSecond
                }
            });
        var savedGiftCard = await context.GiftCards.SingleAsync(row => row.Id == giftCard.Id);
        savedGiftCard.StatusAt(DateTime.UtcNow).Should().Be(GiftCardStatus.Redeemed);
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).GiftCardId.Should().BeNull();
    }

    [Fact]
    public async Task A_purchase_with_a_gift_card_that_expired_meanwhile_leaves_the_card_and_wallet_intact()
    {
        var cart = ShoppingCartSeed.CartWithGiftCardThatExpired;
        var giftCard = GiftCardSeed.CardExpiredAfterEnteringIntoCart;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc - giftCard.Amount));

        await AssertRejectedAsync(response);
        await AssertCheckoutUnchangedAsync(cart, WalletSeed.ExpiredGiftCardBuyerWalletWithDeposit);
        await AssertGiftCardNotRedeemedAsync(giftCard);
    }

    [Fact]
    public async Task A_purchase_that_fails_for_lack_of_ec_for_the_rest_leaves_the_applied_gift_card_valid()
    {
        var cart = ShoppingCartSeed.UnfundedCartWithGiftCard;
        var giftCard = GiftCardSeed.CardInUnfundedGiftCardBuyerCart;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc - giftCard.Amount));

        await AssertRejectedAsync(response);
        await AssertCheckoutUnchangedAsync(cart, WalletSeed.UnfundedGiftCardBuyerWalletWithDeposit);
        await AssertGiftCardNotRedeemedAsync(giftCard);
    }

    [Fact]
    public async Task Buying_a_tour_during_its_trial_stores_the_purchase_and_the_conversion_of_the_trial()
    {
        var cart = ShoppingCartSeed.CartWithTriedRiverWalk;
        var trial = TrialSeed.BuyerActiveTrialOfRiverWalk;
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync(CheckoutUrl, await SeenCheckoutAsync(client, cart.TotalInEc));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var token = await context.TourPurchaseTokens.SingleAsync(row => row.BuyerId == cart.UserId);
        token.TourId.Should().Be(trial.TourId);
        var savedTrial = await context.Trials.SingleAsync(row => row.Id == trial.Id);
        savedTrial.ConvertedAt.Should().Be(token.PurchasedAt);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_checkout(string? role, HttpStatusCode expected)
    {
        using var client = role is null
            ? Factory.CreateClient()
            : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        var response = await client.PostAsJsonAsync(CheckoutUrl, new CheckoutDto(0));

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Simultaneous_purchases_charge_the_wallet_only_once()
    {
        var cart = ShoppingCartSeed.FundedCheckoutCart;
        var wallet = WalletSeed.ExplorerWalletWithDeposit;
        using var firstClient = Factory.CreateClientFor(cart.UserId, "explorer");
        using var secondClient = Factory.CreateClientFor(cart.UserId, "explorer");

        var quote = await SeenCheckoutAsync(firstClient, cart.TotalInEc);

        var responses = await Task.WhenAll(
            firstClient.PostAsJsonAsync(CheckoutUrl, quote),
            secondClient.PostAsJsonAsync(CheckoutUrl, quote));

        responses.Select(response => response.StatusCode).Should().BeEquivalentTo(
            [HttpStatusCode.NoContent, HttpStatusCode.BadRequest]);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedWallet = await context.Wallets.Include(row => row.Transactions)
            .SingleAsync(row => row.Id == wallet.Id);
        savedWallet.Balance.Should().Be(wallet.Balance - (int)cart.TotalInEc);
        savedWallet.Transactions.Where(row => row.Kind == WalletTransactionKind.Purchase)
            .Select(row => new { row.TourId, row.Amount }).Should().BeEquivalentTo(
                cart.Items.Select(item => new { TourId = (Guid?)item.TourId, Amount = -item.PriceInEc }));
        var tokens = await context.TourPurchaseTokens.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        tokens.Select(token => token.TourId).Should().BeEquivalentTo(cart.Items.Select(item => item.TourId));
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).Items.Should().BeEmpty();
    }
    private static async Task<CheckoutDto> SeenCheckoutAsync(HttpClient client, long seenTotalInEc)
    {
        var cart = await client.GetFromJsonAsync<ShoppingCartDto>("/api/payment/cart", JsonOptions);
        return new CheckoutDto(seenTotalInEc, cart!.Confirmation);
    }

    private static Task AssertRejectedAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        return Task.CompletedTask;
    }

    private async Task AssertCheckoutUnchangedAsync(Cart cart, Wallet? wallet)
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedCart = await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id);
        savedCart.Items.Should().BeEquivalentTo(cart.Items);
        savedCart.CouponIds.Should().Equal(cart.CouponIds);
        savedCart.GiftCardId.Should().Be(cart.GiftCardId);
        var savedWallet = await context.Wallets.Include(row => row.Transactions)
            .SingleOrDefaultAsync(row => row.UserId == cart.UserId);
        if (wallet is null)
        {
            savedWallet.Should().BeNull();
        }
        else
        {
            savedWallet.Should().NotBeNull();
            savedWallet!.Balance.Should().Be(wallet.Balance);
            savedWallet.Transactions.Should().BeEquivalentTo(wallet.Transactions);
        }

        var tokens = await context.TourPurchaseTokens.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        tokens.Should().BeEquivalentTo(TourPurchaseTokenSeed.All.Where(row => row.BuyerId == cart.UserId));
        (await context.Sales.AnyAsync(row => row.BuyerId == cart.UserId)).Should().BeFalse();
    }

    private async Task AssertGiftCardNotRedeemedAsync(GiftCard giftCard)
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedGiftCard = await context.GiftCards.SingleAsync(row => row.Id == giftCard.Id);
        savedGiftCard.RedeemedAt.Should().BeNull();
    }

}

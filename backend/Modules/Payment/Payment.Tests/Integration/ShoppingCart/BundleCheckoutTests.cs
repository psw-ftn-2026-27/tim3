using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payment.Application.BundleCatalog;
using Payment.Application.ShoppingCart;
using Payment.Domain.BundlePurchases;
using Payment.Domain.Trials;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.ShoppingCart;

public class BundleCheckoutTests : BaseIntegrationTest
{
    private const string CartUrl = "/api/payment/cart";
    private const string CheckoutUrl = CartUrl + "/checkout";

    public BundleCheckoutTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Theory]
    [InlineData("funded")]
    [InlineData("partly owned")]
    [InlineData("free with new tour")]
    [InlineData("free with everything owned")]
    public async Task A_bundle_purchase_records_its_price_and_grants_only_missing_tours(string scenario)
    {
        var cart = scenario switch
        {
            "funded" => BundleCheckoutSeed.Funded,
            "partly owned" => BundleCheckoutSeed.PartlyOwned,
            "free with new tour" => BundleCheckoutSeed.ZeroWithNewTour,
            _ => BundleCheckoutSeed.AllOwned
        };
        object[] extra = scenario == "free with everything owned" ? [BundleCheckoutSeed.ExplorerFreeWalk] : [];
        Prepare(cart, extra);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await GetCheckoutAsync(client);
        var item = cart.Items.Single();
        var expectedPrice = scenario switch { "funded" => 30, "partly owned" => 5, _ => 0 };
        var before = await SnapshotAsync(cart);

        var response = await client.PostAsJsonAsync(CheckoutUrl, quote);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var purchase = await context.BundlePurchases.SingleAsync(row => row.BuyerId == cart.UserId && row.BundleId == item.BundleId);
        purchase.PriceInEc.Should().Be(expectedPrice);
        purchase.CouponId.Should().BeNull();
        var wallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.UserId == cart.UserId);
        wallet.Balance.Should().Be(before.Balance - expectedPrice);
        wallet.Transactions.Where(row => row.BundleId == item.BundleId).Should().ContainSingle();
        var tokens = await context.TourPurchaseTokens.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        tokens.Where(token => before.Tokens.Any(original => original.Id == token.Id)).Should().BeEquivalentTo(before.Tokens);
        var expectedNew = scenario switch
        {
            "funded" => new[] { ProductSeed.CityWalk.TourId, ProductSeed.MuseumWalk.TourId },
            "partly owned" => [ProductSeed.MuseumWalk.TourId],
            "free with new tour" => [ProductSeed.FreeWalk.TourId],
            _ => Array.Empty<Guid>()
        };
        tokens.Where(token => !before.Tokens.Any(original => original.Id == token.Id))
            .Select(token => token.TourId).Should().BeEquivalentTo(expectedNew);
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task A_coupon_is_recorded_once_and_the_bundle_price_excludes_the_gift_card()
    {
        var cart = BundleCheckoutSeed.WithCouponAndGiftCard;
        Prepare(cart, BundleCheckoutSeed.CheckoutGiftCard);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await GetCheckoutAsync(client);

        var response = await client.PostAsJsonAsync(CheckoutUrl, quote);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await AssertDiscountedPurchaseAsync(cart);
    }

    [Theory]
    [InlineData("unfunded")]
    [InlineData("archived")]
    [InlineData("unavailable tour")]
    [InlineData("already purchased")]
    [InlineData("overlap")]
    public async Task A_rejected_bundle_checkout_keeps_the_cart_and_all_purchase_state(string reason)
    {
        var cart = reason switch
        {
            "unfunded" => BundleCheckoutSeed.Unfunded,
            "archived" => BundleCheckoutSeed.Archived,
            "unavailable tour" => BundleCheckoutSeed.Unavailable,
            "overlap" => BundleCheckoutSeed.Conflicting,
            _ => BundleCheckoutSeed.Funded
        };
        object[] extra = reason == "already purchased" ? [BundleCheckoutSeed.PriorPurchase] : [];
        Prepare(cart, extra);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await GetCheckoutAsync(client);
        var before = await SnapshotAsync(cart);

        var response = await client.PostAsJsonAsync(CheckoutUrl, quote);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var after = await SnapshotAsync(cart);
        after.Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task A_covered_bundle_still_requires_reconfirmation_when_the_breakdown_changes()
    {
        var cart = BundleCheckoutSeed.FullyCovered;
        Prepare(cart);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await GetCheckoutAsync(client);
        quote.SeenTotalInEc.Should().Be(0);
        var original = quote.Confirmation!;
        var item = original.Items.Single();
        var previous = original with
        {
            UnusedGiftCardInEc = original.UnusedGiftCardInEc - 1,
            Items = [item with { CouponDiscountInEc = item.CouponDiscountInEc - 1, GiftCardInEc = item.GiftCardInEc + 1 }]
        };
        var before = await SnapshotAsync(cart);

        var response = await client.PostAsJsonAsync(CheckoutUrl, quote with { Confirmation = previous });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        error!.Title.Should().Contain("confirm the purchase again");
        (await SnapshotAsync(cart)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Simultaneous_bundle_checkouts_do_not_repeat_any_write()
    {
        var cart = BundleCheckoutSeed.WithCouponAndGiftCard;
        Prepare(cart, BundleCheckoutSeed.CheckoutGiftCard);
        using var first = Factory.CreateClientFor(cart.UserId, "explorer");
        using var second = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await GetCheckoutAsync(first);

        var responses = await Task.WhenAll(
            first.PostAsJsonAsync(CheckoutUrl, quote), second.PostAsJsonAsync(CheckoutUrl, quote));

        responses.Select(response => response.StatusCode).Should().BeEquivalentTo(
            [HttpStatusCode.NoContent, HttpStatusCode.BadRequest]);
        await AssertDiscountedPurchaseAsync(cart);
    }

    [Fact]
    public async Task The_preview_returns_the_sale_id_and_marks_an_existing_purchase()
    {
        var cart = BundleCheckoutSeed.Funded;
        Prepare(cart, BundleCheckoutSeed.PriorPurchase);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var preview = await client.GetFromJsonAsync<BundlePreviewDto>(
            $"/api/payment/bundles/{BundleCheckoutSeed.PriorPurchase.BundleId}", JsonOptions);

        preview!.ProductId.Should().Be(BundleSeed.CityAndMuseumOffer.Id);
        preview.IsPurchased.Should().BeTrue();
    }

    [Theory]
    [InlineData(true, true, TrialPhase.Converted)]
    [InlineData(false, true, TrialPhase.Expired)]
    [InlineData(true, false, TrialPhase.Active)]
    public async Task Bundle_checkout_changes_an_active_trial_only_when_it_grants_the_tour(
        bool active, bool confirmed, TrialPhase expected)
    {
        var cart = BundleCheckoutSeed.WithCouponAndGiftCard;
        var beforeCheckout = DateTime.UtcNow;
        var startedAt = beforeCheckout.AddDays(active ? -1 : -Trial.DurationInDays - 1);
        var trial = new Trial(cart.UserId, ProductSeed.CityWalk.TourId, 1, startedAt);
        Prepare(cart, BundleCheckoutSeed.CheckoutGiftCard, trial);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");
        var quote = await GetCheckoutAsync(client);
        if (!confirmed)
        {
            quote = quote with { SeenTotalInEc = quote.SeenTotalInEc + 1 };
        }
        var before = await SnapshotAsync(cart);

        using var response = await client.PostAsJsonAsync(CheckoutUrl, quote);

        response.StatusCode.Should().Be(confirmed ? HttpStatusCode.NoContent : HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var savedTrial = await context.Trials.SingleAsync(row => row.Id == trial.Id);
        savedTrial.StatusAt(DateTime.UtcNow).Should().Be(expected);
        if (confirmed)
        {
            await AssertDiscountedPurchaseAsync(cart);
        }
        else
        {
            (await SnapshotAsync(cart)).Should().BeEquivalentTo(before);
        }
    }

    private async Task AssertDiscountedPurchaseAsync(Cart cart)
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        var purchase = (await context.BundlePurchases.Where(row => row.BuyerId == cart.UserId).ToListAsync())
            .Should().ContainSingle().Which;
        purchase.PriceInEc.Should().Be(24);
        purchase.CouponId.Should().Be(CouponSeed.AuthorGeneralCoupon.Id);
        var tokens = await context.TourPurchaseTokens.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        tokens.Select(token => token.TourId).Should().BeEquivalentTo(
            [ProductSeed.CityWalk.TourId, ProductSeed.MuseumWalk.TourId]);
        tokens.Should().OnlyContain(token => token.CouponId == null);
        var savedCard = await context.GiftCards.SingleAsync(row => row.Id == BundleCheckoutSeed.CheckoutGiftCard.Id);
        savedCard.RedeemedAt.Should().NotBeNull();
        var wallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.UserId == cart.UserId);
        wallet.Balance.Should().Be(6);
        wallet.Transactions.Where(transaction => transaction.BundleId == purchase.BundleId)
            .Should().ContainSingle().Which.Amount.Should().Be(-14);
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).Items.Should().BeEmpty();
    }

    private static async Task<CheckoutDto> GetCheckoutAsync(HttpClient client)
    {
        var cart = await client.GetFromJsonAsync<ShoppingCartDto>(CartUrl, JsonOptions);
        return new CheckoutDto(cart!.TotalFromWalletInEc, cart.Confirmation);
    }

    private async Task<CheckoutSnapshot> SnapshotAsync(Cart cart)
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        var wallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.UserId == cart.UserId);
        var savedCart = await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id);
        var tokens = await context.TourPurchaseTokens.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        var purchases = await context.BundlePurchases.Where(row => row.BuyerId == cart.UserId).ToListAsync();
        var giftCard = await context.GiftCards.SingleOrDefaultAsync(row => row.Id == savedCart.GiftCardId);
        return new CheckoutSnapshot(wallet.Balance, wallet.Transactions, savedCart.Items, savedCart.CouponIds,
            savedCart.GiftCardId, tokens, purchases, giftCard?.RedeemedAt);
    }

    private void Prepare(Cart cart, params object[] extra)
    {
        Factory.Reseed<PaymentDbContext>([
            .. PaymentSeed.All.Where(entity => entity is not Cart),
            .. BundleSeed.All, .. BundleSeed.Offers, .. BundleCatalogSeed.All, .. BundleCatalogSeed.Offers,
            cart, .. extra]);
    }

    private sealed record CheckoutSnapshot(
        int Balance,
        IReadOnlyCollection<WalletTransaction> Transactions,
        IReadOnlyCollection<Payment.Domain.ShoppingCarts.OrderItem> Items,
        IReadOnlyList<Guid> CouponIds,
        Guid? GiftCardId,
        IReadOnlyList<Payment.Domain.TourPurchases.TourPurchaseToken> Tokens,
        IReadOnlyList<BundlePurchase> Purchases,
        DateTime? RedeemedAt);
}

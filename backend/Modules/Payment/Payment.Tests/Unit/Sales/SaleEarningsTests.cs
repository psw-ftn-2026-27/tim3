using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.PartnerCampaigns;
using Payment.Domain.PartnerCollections;
using Payment.Domain.PartnerSales;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchases;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Sales;

public sealed class SaleEarningsTests
{
    private static readonly DateTime Now = new(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Each_author_earns_only_from_their_own_product_in_the_cart()
    {
        var cityWalk = new Product(Guid.NewGuid(), "City walk", Guid.NewGuid(), 100);
        var museumWalk = new Product(Guid.NewGuid(), "Museum walk", Guid.NewGuid(), 40);
        var cart = CartWith(cityWalk, museumWalk);
        var cityAuthor = new Wallet(cityWalk.AuthorId);
        var museumAuthor = new Wallet(museumWalk.AuthorId);

        var purchase = Checkout(cart, FundedBuyerWallet(cart.UserId, 140), [cityAuthor, museumAuthor], 140);

        cityAuthor.Balance.Should().Be(85);
        museumAuthor.Balance.Should().Be(34);
        purchase.Sales.Select(sale => new { sale.ProductId, sale.AuthorId, sale.Split.PaidInEc }).Should().BeEquivalentTo(new[]
        {
            new { ProductId = cityWalk.Id, cityWalk.AuthorId, PaidInEc = 100 },
            new { ProductId = museumWalk.Id, museumWalk.AuthorId, PaidInEc = 40 }
        });
    }

    [Fact]
    public void The_earnings_are_shared_from_the_price_after_the_coupon_and_a_gift_card_does_not_lower_it()
    {
        var product = new Product(Guid.NewGuid(), "City walk", Guid.NewGuid(), 100);
        var cart = CartWith(product);
        var coupon = new Coupon(
            product.AuthorId, new CouponRequest(null, 20, DateOnly.FromDateTime(Now).AddDays(10)), CouponCode.Generate(), Now);
        var giftCard = new GiftCard(Guid.NewGuid(), cart.UserId, 30, null, Now.AddDays(-1));
        var purchasing = new CartPurchasing(new CartPricing(new CouponAllocation()));
        purchasing.EnterCoupon(cart, coupon, new HashSet<Guid>(), DateOnly.FromDateTime(Now));
        purchasing.EnterGiftCard(cart, giftCard, Now);
        var author = new Wallet(product.AuthorId);

        var purchase = Checkout(cart, FundedBuyerWallet(cart.UserId, 50), [author], 50, [coupon], giftCard);

        purchase.Sales.Should().ContainSingle().Which.Split.PaidInEc.Should().Be(80);
        author.Balance.Should().Be(68);
    }

    [Fact]
    public void A_product_paid_1_ec_has_a_sale_but_leaves_no_row_in_the_authors_wallet()
    {
        var product = new Product(Guid.NewGuid(), "Short walk", Guid.NewGuid(), 1);
        var cart = CartWith(product);
        var author = new Wallet(product.AuthorId);

        var purchase = Checkout(cart, FundedBuyerWallet(cart.UserId, 1), [author], 1);

        purchase.Sales.Should().ContainSingle().Which.Split.PlatformShareInEc.Should().Be(1);
        author.Balance.Should().Be(0);
        author.Transactions.Should().BeEmpty();
    }

    [Fact]
    public void Buying_a_free_tour_succeeds_without_a_sale()
    {
        var product = new Product(Guid.NewGuid(), "Free walk", Guid.NewGuid(), 0);
        var cart = CartWith(product);
        var author = new Wallet(product.AuthorId);

        var purchase = Checkout(cart, new Wallet(cart.UserId), [author], 0);

        purchase.Tokens.Should().ContainSingle();
        purchase.Sales.Should().BeEmpty();
        author.Transactions.Should().BeEmpty();
    }

    [Fact]
    public void A_partners_commission_comes_out_of_the_authors_share_and_the_shares_add_up_to_the_paid_amount()
    {
        var product = new Product(Guid.NewGuid(), "River walk", Guid.NewGuid(), 100);
        var cart = CartWith(product);
        var wallet = FundedBuyerWallet(cart.UserId, 100);
        var author = new Wallet(product.AuthorId);
        var partnerSale = PartnerSaleOf(product, cart.UserId, 10);

        var purchase = Checkout(cart, wallet, [author], 100, partnerSales: [partnerSale]);

        var split = purchase.Sales.Single().Split;
        author.Balance.Should().Be(75);
        partnerSale.CommissionInEc.Should().Be(10);
        split.PlatformShareInEc.Should().Be(15);
        (split.AuthorShareInEc + partnerSale.CommissionInEc + split.PlatformShareInEc).Should().Be(100);
    }

    // Guards that the buyer is charged before the earnings are added: 20 EC would cover 100 EC
    // only with the 85 EC earned from the same purchase.
    [Fact]
    public void An_author_cannot_pay_for_their_own_tour_with_the_earnings_from_it()
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 100);
        var cart = new ShoppingCart(authorId);
        cart.AddItem(product);
        var wallet = FundedBuyerWallet(authorId, 20);

        var checkout = () => Checkout(cart, wallet, [], 100);

        checkout.Should().Throw<DomainException>();
        wallet.Balance.Should().Be(20);
    }

    private static PartnerSale PartnerSaleOf(Product product, Guid buyerId, int commissionPercent)
    {
        var today = DateOnly.FromDateTime(Now);
        var campaign = new PartnerCampaign(product.AuthorId, "Campaign", new CampaignPeriod(today, today),
            new CommissionRate(commissionPercent), [product.Id], Now);
        var collection = new PartnerCollection(Guid.NewGuid(), "Weekend walks", "One suggested walk.");
        new PartnerRecommendationSelection().AddRecommendation(collection, product, campaign, true, Now);
        collection.Publish();
        var referral = new PartnerReferral(collection.PartnerId, collection.Id, campaign.Id);
        var purchase = new ReferredTourPurchase(
            new TourPurchaseToken(buyerId, product.TourId, Now), product.Id, product.AuthorId, referral, product.PriceInEc);
        return new PartnerSaleEligibility().Record(purchase, collection, campaign)!;
    }

    private static ShoppingCart CartWith(params Product[] products)
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        foreach (var product in products)
        {
            cart.AddItem(product);
        }

        return cart;
    }

    private static Wallet FundedBuyerWallet(Guid buyerId, int balance)
    {
        var wallet = new Wallet(buyerId);
        wallet.Deposit(balance, Guid.NewGuid(), Now.AddHours(-1));
        return wallet;
    }

    private static CartPurchase Checkout(
        ShoppingCart cart, Wallet wallet, IReadOnlyCollection<Wallet> authorWallets, long seenTotal,
        IReadOnlyCollection<Coupon>? coupons = null, GiftCard? giftCard = null,
        IReadOnlyCollection<PartnerSale>? partnerSales = null)
    {
        var noIds = new HashSet<Guid>();
        var contents = new CartContents(new Dictionary<Guid, CartBundleOffer>(), noIds);
        var pricing = new CartPricing(new CouponAllocation());
        var quote = pricing.Price(cart, coupons ?? [], noIds, giftCard, Now, contents).Confirmation(cart, contents);
        var available = cart.Items.Select(item => item.TourId!.Value).ToHashSet();
        var purchasing = new CartPurchasing(pricing);
        var purchase = purchasing.Checkout(
            cart, wallet, coupons ?? [], giftCard, new BuyerHistory(noIds, noIds), contents, [], available, seenTotal, quote, Now);
        purchasing.PayEarnings(purchase, partnerSales ?? [], wallet, authorWallets);
        return purchase;
    }
}

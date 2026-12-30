using FluentAssertions;
using Payment.Domain.Earnings;
using Payment.Domain.Products;
using Payment.Domain.Sales;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Xunit;

namespace Payment.Tests.Unit.Earnings;

public sealed class EarningsSummaryTests
{
    private static readonly DateTime TenthOfJanuary = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime AfterThePeriod = new(2027, 2, 11, 9, 0, 0, DateTimeKind.Utc);

    private static readonly Guid AuthorId = Guid.NewGuid();
    private static readonly Product CityWalk = new(Guid.NewGuid(), "City walk", AuthorId, 100);
    private static readonly Product LakeWalk = new(Guid.NewGuid(), "Lake walk", AuthorId, 60);
    private static readonly Product LakeBundle = Product.ForBundle(Guid.NewGuid(), "Lake bundle", AuthorId, 40);
    private static readonly Product OtherAuthorsWalk = new(Guid.NewGuid(), "Other walk", Guid.NewGuid(), 50);

    [Fact]
    public void The_authors_earnings_are_their_shares_by_source_and_the_total_is_the_sum_of_the_sources()
    {
        var sales = Bought(CityWalk, LakeBundle);
        var payouts = new[] { PaidOut(100, CityWalk, LakeWalk) };

        var earnings = new EarningsSummary().ForAuthor(AuthorId, sales, payouts, [CityWalk, LakeWalk, LakeBundle]);

        (earnings.TourSalesInEc, earnings.BundleSalesInEc, earnings.EpicSubscriptionsInEc).Should().Be((85, 34, 50));
        earnings.TotalInEc.Should().Be(85 + 34 + 50);
        earnings.Products.Single(row => row.ProductId == CityWalk.Id).TotalInEc.Should().Be(85 + 25);
    }

    [Fact]
    public void The_sale_count_counts_only_sales_and_there_is_no_average_without_sales()
    {
        var payouts = new[] { PaidOut(100, CityWalk) };

        var earnings = new EarningsSummary().ForAuthor(AuthorId, [], payouts, [CityWalk]);

        earnings.SaleCount.Should().Be(0);
        earnings.AverageSaleInEc.Should().BeNull();
        earnings.EpicSubscriptionsInEc.Should().Be(50);
    }

    [Fact]
    public void From_a_payout_the_author_gets_only_the_shares_of_their_own_tours()
    {
        var payouts = new[] { PaidOut(100, CityWalk, OtherAuthorsWalk) };

        var earnings = new EarningsSummary().ForAuthor(AuthorId, [], payouts, [CityWalk]);

        earnings.EpicSubscriptionsInEc.Should().Be(25);
    }

    [Fact]
    public void The_platform_earns_the_commission_of_sales_rare_payments_the_commission_of_epic_and_epic_without_a_payout()
    {
        var sales = Bought(CityWalk);
        var rare = SubscribedTo(SubscriptionTier.Rare, 50).Periods;
        var payouts = new[] { PaidOut(100, CityWalk, LakeWalk), PaidOut(100) };

        var earnings = new EarningsSummary().ForPlatform(sales, rare, payouts);

        (earnings.PurchaseCommissionInEc, earnings.RareSubscriptionsInEc, earnings.EpicCommissionInEc, earnings.EpicWithoutPayoutInEc)
            .Should().Be((15, 50, 50, 100));
        earnings.TotalInEc.Should().Be(15 + 50 + 50 + 100);
    }

    [Fact]
    public void For_sales_rare_periods_and_payouts_the_earnings_of_the_author_and_the_platform_add_up_to_what_was_paid()
    {
        var sales = Bought(CityWalk, LakeBundle);
        var rare = SubscribedTo(SubscriptionTier.Rare, 50).Periods;
        var payouts = new[] { PaidOut(100, CityWalk, LakeWalk), PaidOut(100) };

        var author = new EarningsSummary().ForAuthor(AuthorId, sales, payouts, [CityWalk, LakeWalk, LakeBundle]);
        var platform = new EarningsSummary().ForPlatform(sales, rare, payouts);

        (author.TotalInEc + platform.TotalInEc).Should().Be(100 + 40 + 50 + 100 + 100);
    }

    // The bundle's only tour is Lake walk, which the buyer does not own, so it is paid in full.
    private static List<Sale> Bought(params Product[] products)
    {
        var contents = new CartContents(
            new Dictionary<Guid, CartBundleOffer>
            {
                [LakeBundle.BundleId!.Value] = new(true, [new(LakeWalk.TourId, LakeWalk.Name, LakeWalk.PriceInEc)])
            },
            new HashSet<Guid>());
        var cart = new ShoppingCart(Guid.NewGuid());
        foreach (var product in products)
        {
            cart.AddItem(product, contents);
        }

        var total = products.Sum(product => product.PriceInEc);
        var buyer = new Wallet(cart.UserId);
        buyer.Deposit(total, Guid.NewGuid(), TenthOfJanuary.AddDays(-1));
        var noIds = new HashSet<Guid>();
        var pricing = new CartPricing(new CouponAllocation());
        var quote = pricing.Price(cart, [], noIds, null, TenthOfJanuary, contents).Confirmation(cart, contents);
        var available = new HashSet<Guid> { CityWalk.TourId, LakeWalk.TourId };
        return new CartPurchasing(pricing).Checkout(
            cart, buyer, [], null, new BuyerHistory(noIds, noIds), contents, [], available, total,
            quote, TenthOfJanuary).Sales.ToList();
    }

    private static SubscriptionPayout PaidOut(int price, params Product[] walked)
    {
        var subscription = SubscribedTo(SubscriptionTier.Epic, price);
        var wallets = walked.Select(tour => tour.AuthorId).Distinct().Select(authorId => new Wallet(authorId)).ToList();
        return new EpicPayoutCalculation().PayOut(
            subscription, subscription.Periods.Single().Id, walked.Select(tour => tour.TourId).ToList(), walked,
            new HashSet<Guid>(), wallets, AfterThePeriod);
    }

    private static Subscription SubscribedTo(SubscriptionTier tier, int price)
    {
        var subscription = new Subscription(Guid.NewGuid());
        var wallet = new Wallet(subscription.BuyerId);
        wallet.Deposit(price, Guid.NewGuid(), TenthOfJanuary.AddDays(-1));
        var prices = tier == SubscriptionTier.Rare ? new SubscriptionPrices(price, price + 1) : new SubscriptionPrices(price - 1, price);
        new SubscriptionPurchase().Subscribe(subscription, wallet, prices, tier, price, TenthOfJanuary);
        return subscription;
    }
}

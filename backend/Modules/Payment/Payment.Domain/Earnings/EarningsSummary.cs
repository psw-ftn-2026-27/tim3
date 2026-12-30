using Payment.Domain.Products;
using Payment.Domain.Sales;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;

namespace Payment.Domain.Earnings;

// The earnings of an author and of the platform, from the same records of sales and payouts and never
// from a wallet balance, so the two always add up to what was paid.
public sealed class EarningsSummary
{
    // Analytics P1, P3: only the author's own sales and the shares of the author's own tours count.
    // The products are the author's, tours and bundles, and give each share its tour's product.
    public AuthorEarnings ForAuthor(
        Guid authorId,
        IReadOnlyCollection<Sale> sales,
        IReadOnlyCollection<SubscriptionPayout> payouts,
        IReadOnlyCollection<Product> products)
    {
        var ownSales = sales.Where(sale => sale.AuthorId == authorId).ToList();
        var shares = payouts.SelectMany(payout => payout.Shares).Where(share => share.AuthorId == authorId).ToList();
        var tourProducts = products
            .Where(product => product.AuthorId == authorId && product.BundleId is null)
            .ToDictionary(product => product.TourId, product => product.Id);
        var bundleProductIds = products.Where(product => product.BundleId is not null).Select(product => product.Id).ToHashSet();

        var rows = products
            .Where(product => product.AuthorId == authorId)
            .Select(product =>
            {
                var sold = ownSales.Where(sale => sale.ProductId == product.Id).Sum(sale => (long)sale.Split.AuthorShareInEc);
                var epic = shares
                    .Where(share => tourProducts.GetValueOrDefault(share.TourId) == product.Id)
                    .Sum(share => (long)share.AmountInEc);
                return bundleProductIds.Contains(product.Id)
                    ? new ProductEarnings(product.Id, 0, sold, epic)
                    : new ProductEarnings(product.Id, sold, 0, epic);
            })
            .Where(row => row.TotalInEc > 0)
            .ToList();

        var fromSales = ownSales.Sum(sale => (long)sale.Split.AuthorShareInEc);
        return new AuthorEarnings(
            rows.Sum(row => row.TourSalesInEc),
            rows.Sum(row => row.BundleSalesInEc),
            rows.Sum(row => row.EpicSubscriptionsInEc),
            ownSales.Count,
            ownSales.Count == 0 ? null : fromSales / ownSales.Count,
            rows);
    }

    // Platform P2, P5: a Rare payment counts once it is paid, an Epic one only once it is paid out.
    // The remainders of rounding stay in the platform's share of each record, so in their source.
    public PlatformEarnings ForPlatform(
        IReadOnlyCollection<Sale> sales,
        IReadOnlyCollection<SubscriptionPeriod> periods,
        IReadOnlyCollection<SubscriptionPayout> payouts)
    {
        return new PlatformEarnings(
            sales.Sum(sale => (long)sale.Split.PlatformShareInEc),
            periods.Where(period => period.Tier == SubscriptionTier.Rare).Sum(period => (long)period.PaidInEc),
            payouts.Where(payout => payout.Shares.Count > 0).Sum(payout => (long)payout.PlatformShareInEc),
            payouts.Where(payout => payout.Shares.Count == 0).Sum(payout => (long)payout.PaidInEc));
    }
}

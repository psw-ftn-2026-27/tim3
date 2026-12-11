using Payment.Application.BundlePurchases;
using Payment.Application.Bundles;
using Payment.Application.Products;
using Payment.Domain.Bundles;
using Payment.Domain.ShoppingCarts;

namespace Payment.Application.ShoppingCart;

public sealed class CartContentsReader
{
    private readonly IBundleReadRepository _bundles;
    private readonly IProductRepository _products;
    private readonly ITourPurchaseTokenRepository _tokens;
    private readonly IBundlePurchaseRepository _purchases;

    public CartContentsReader(
        IBundleReadRepository bundles,
        IProductRepository products,
        ITourPurchaseTokenRepository tokens,
        IBundlePurchaseRepository purchases)
    {
        _bundles = bundles;
        _products = products;
        _tokens = tokens;
        _purchases = purchases;
    }

    public async Task<CartContents> ReadAsync(Guid buyerId, IEnumerable<Guid?> bundleIds)
    {
        var offers = new Dictionary<Guid, CartBundleOffer>();
        var ids = bundleIds.OfType<Guid>().Distinct().ToArray();
        if (ids.Length != 0)
        {
            var products = (await _products.GetBundleOffersAsync(ids)).ToDictionary(product => product.BundleId!.Value);
            foreach (var id in ids)
            {
                var details = await _bundles.GetDetailsAsync(id);
                if (details is null)
                {
                    continue;
                }

                var onOffer = details.Bundle.Status == BundleStatus.Published
                    && products.GetValueOrDefault(id) is { IsWithdrawn: false };
                var tours = details.Tours.Select(tour => new CartTour(tour.TourId, tour.Name, tour.PriceInEc)).ToList();
                offers.Add(id, new CartBundleOffer(onOffer, tours));
            }
        }

        var ownedTours = (await _tokens.GetPurchasedTourIdsAsync(buyerId)).ToHashSet();
        return new CartContents(offers, ownedTours);
    }

    public async Task<BuyerHistory> ReadHistoryAsync(Guid buyerId)
    {
        var bundles = (await _purchases.GetPurchasedBundleIdsAsync(buyerId)).ToHashSet();
        return new BuyerHistory(bundles, await GetUsedCouponIdsAsync(buyerId));
    }

    public async Task<HashSet<Guid>> GetUsedCouponIdsAsync(Guid buyerId)
    {
        var tours = await _tokens.GetUsedCouponIdsAsync(buyerId);
        var bundles = await _purchases.GetUsedCouponIdsAsync(buyerId);
        return tours.Concat(bundles).ToHashSet();
    }
}

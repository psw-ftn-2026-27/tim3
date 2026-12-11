namespace Payment.Domain.ShoppingCarts;

public sealed record CartTour(Guid TourId, string Name, int PriceInEc);

public sealed record CartBundleOffer(bool IsOnOffer, IReadOnlyList<CartTour> Tours);

public sealed class CartContents
{
    private readonly IReadOnlyDictionary<Guid, CartBundleOffer> _bundles;
    private readonly IReadOnlySet<Guid> _ownedTourIds;

    public CartContents(IReadOnlyDictionary<Guid, CartBundleOffer> bundles, IReadOnlySet<Guid> ownedTourIds)
    {
        _bundles = bundles;
        _ownedTourIds = ownedTourIds;
    }

    public bool IsBundleOnOffer(Guid bundleId) => _bundles.GetValueOrDefault(bundleId)?.IsOnOffer == true;
    public bool OwnsTour(Guid tourId) => _ownedTourIds.Contains(tourId);

    public IReadOnlyList<CartTour> ToursFor(OrderItem item)
    {
        if (item.TourId is Guid tourId)
        {
            return [new CartTour(tourId, item.Name, item.PriceInEc)];
        }

        return item.BundleId is Guid bundleId
            ? ToursForBundle(bundleId)
            : [];
    }

    public IReadOnlyList<CartTour> ToursForBundle(Guid bundleId) => _bundles.GetValueOrDefault(bundleId)?.Tours ?? [];

    public IEnumerable<CartTour> UnownedToursFor(OrderItem item)
    {
        return ToursFor(item).Where(tour => !OwnsTour(tour.TourId));
    }
}

using Payment.Domain.Bundles;
using Payment.Domain.Products;

namespace Payment.Tests.Integration.Seeds;

internal static class BundleCatalogSeed
{
    public static readonly Bundle WithUnavailableTour;
    public static readonly Bundle WithWithdrawnOffer;
    public static readonly Bundle TiedPrice;
    public static readonly Product UnavailableTourOffer;
    public static readonly Product WithdrawnOffer;
    public static readonly Product TiedPriceOffer;

    static BundleCatalogSeed()
    {
        WithUnavailableTour = Publish("City and archived walk", 5, ProductSeed.CityWalk, ProductSeed.ArchivedWalk);
        WithWithdrawnOffer = Publish("City withdrawn", 6, ProductSeed.CityWalk, ProductSeed.FreeWalk);
        TiedPrice = Publish("City second route", 20, ProductSeed.CityWalk, ProductSeed.FreeWalk);

        UnavailableTourOffer = CreateOffer(WithUnavailableTour);
        WithdrawnOffer = CreateOffer(WithWithdrawnOffer);
        WithdrawnOffer.WithdrawFromSale();
        TiedPriceOffer = CreateOffer(TiedPrice);
    }

    public static Bundle[] All => [WithUnavailableTour, WithWithdrawnOffer, TiedPrice];
    public static Product[] Offers => [UnavailableTourOffer, WithdrawnOffer, TiedPriceOffer];

    public static Bundle[] Available =>
        [BundleSeed.PublishedCityAndMuseum, BundleSeed.PublishedCityAndFree, BundleSeed.PublishedMuseumAndFree, TiedPrice];

    private static Bundle Publish(string name, int priceInEc, Product first, Product second)
    {
        var bundle = new Bundle(first.AuthorId, name, "Two guided tours on one trip.", priceInEc, [first, second]);
        bundle.Publish([first, second], new HashSet<Guid> { first.TourId, second.TourId });
        return bundle;
    }

    private static Product CreateOffer(Bundle bundle)
    {
        return Product.ForBundle(bundle.Id, bundle.Name, bundle.AuthorId, bundle.PriceInEc);
    }
}

namespace Payment.Domain.Bundles;

public static class BundlePricing
{
    public static int Personalize(int bundlePriceInEc, IEnumerable<int> ownedTourPricesInEc)
    {
        var ownedToursTotal = ownedTourPricesInEc.Sum(price => (long)price);
        return (int)Math.Max(0, bundlePriceInEc - ownedToursTotal);
    }
}

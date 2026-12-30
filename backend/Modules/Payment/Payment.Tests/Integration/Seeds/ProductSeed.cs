using Payment.Domain.Products;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class ProductSeed
{
    public static readonly Product CityWalk = new(CheckoutTourSeed.CityWalk.Id, CheckoutTourSeed.CityWalk.Name, WellKnownUsers.ThirdExplorer, 25);
    public static readonly Product FreeWalk = new(CheckoutTourSeed.FreeWalk.Id, CheckoutTourSeed.FreeWalk.Name, WellKnownUsers.ThirdExplorer, 0);
    public static readonly Product MuseumWalk = new(CheckoutTourSeed.MuseumWalk.Id, CheckoutTourSeed.MuseumWalk.Name, WellKnownUsers.ThirdExplorer, 15);
    public static readonly Product SummitWalk = new(
        CheckoutTourSeed.SummitWalk.Id, CheckoutTourSeed.SummitWalk.Name, WellKnownUsers.ThirdExplorer, 100);
    public static readonly Product ArchivedWalk = new(CheckoutTourSeed.ArchivedWalk.Id, CheckoutTourSeed.ArchivedWalk.Name, WellKnownUsers.ThirdExplorer, 10);
    public static readonly Product OtherAuthorRiverWalk = new(
        CheckoutTourSeed.OtherAuthorRiverWalk.Id, CheckoutTourSeed.OtherAuthorRiverWalk.Name, WellKnownUsers.FourthExplorer, 20);

    // Offers a trial that nobody has tried yet.
    public static readonly Product OtherAuthorLakeWalkWithUntriedTrial = new(
        CheckoutTourSeed.OtherAuthorLakeWalk.Id, CheckoutTourSeed.OtherAuthorLakeWalk.Name, WellKnownUsers.FourthExplorer, 30);

    static ProductSeed()
    {
        OtherAuthorRiverWalk.OfferTrial(WellKnownUsers.FourthExplorer, 1);
        OtherAuthorLakeWalkWithUntriedTrial.OfferTrial(WellKnownUsers.FourthExplorer, 2);
    }

    public static Product[] All =>
        [CityWalk, FreeWalk, MuseumWalk, ArchivedWalk, OtherAuthorRiverWalk, OtherAuthorLakeWalkWithUntriedTrial];
}

using Payment.Domain.Products;

namespace Exploration.Tests.Integration.Seeds;

internal static class ProductSeed
{
    public static readonly Product SavedDuringPublication = new(
        TourSeed.PublicationWithSavedOffer.Id, TourSeed.PublicationWithSavedOffer.Name, TourSeed.PublicationWithSavedOffer.AuthorId, 35);

    public static readonly Product PublishedVineyards = new(
        TourSeed.PublishedVineyards.Id, TourSeed.PublishedVineyards.Name, TourSeed.PublishedVineyards.AuthorId, 75);

    public static readonly Product ArchivedHomesteads = new(
        TourSeed.ArchivedHomesteads.Id, TourSeed.ArchivedHomesteads.Name, TourSeed.ArchivedHomesteads.AuthorId, 0);

    public static readonly Product PaidFortressGalleriesWithoutTrial = new(
        TourSeed.PublishedPaidFortressGalleries.Id, TourSeed.PublishedPaidFortressGalleries.Name, TourSeed.PublishedPaidFortressGalleries.AuthorId, 40);

    public static readonly Product PaidLimanWithTwoFreeKeyPoints = new(
        TourSeed.PublishedPaidLiman.Id, TourSeed.PublishedPaidLiman.Name, TourSeed.PublishedPaidLiman.AuthorId, 50);

    public static readonly Product FreeStrand = new(
        TourSeed.PublishedFreeStrand.Id, TourSeed.PublishedFreeStrand.Name, TourSeed.PublishedFreeStrand.AuthorId, 0);

    static ProductSeed()
    {
        PaidLimanWithTwoFreeKeyPoints.OfferTrial(TourSeed.PublishedPaidLiman.AuthorId, 2);
    }

    public static Product[] All =>
        [SavedDuringPublication, PublishedVineyards, ArchivedHomesteads, PaidFortressGalleriesWithoutTrial, PaidLimanWithTwoFreeKeyPoints, FreeStrand];
}

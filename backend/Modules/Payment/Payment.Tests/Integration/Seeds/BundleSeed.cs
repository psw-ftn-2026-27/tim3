using Payment.Domain.Bundles;
using Payment.Domain.Products;

namespace Payment.Tests.Integration.Seeds;

internal static class BundleSeed
{
    public static readonly Bundle Draft;
    public static readonly Bundle DraftWithUnavailableTour;
    public static readonly Bundle DraftWithConflictingOffer;
    public static readonly Bundle OtherAuthorsDraft;
    public static readonly Bundle PublishedCityAndMuseum;
    public static readonly Bundle PublishedCityAndFree;
    public static readonly Bundle PublishedMuseumAndFree;
    public static readonly Bundle Archived;

    public static readonly Product Conflict;
    public static readonly Product CityAndMuseumOffer;
    public static readonly Product CityAndFreeOffer;
    public static readonly Product MuseumAndFreeOffer;
    public static readonly Product ArchivedOffer;

    static BundleSeed()
    {
        const string description = "Explore the city through these guided tours.";
        var city = ProductSeed.CityWalk;
        var museum = ProductSeed.MuseumWalk;
        var free = ProductSeed.FreeWalk;
        var archived = ProductSeed.ArchivedWalk;
        var other = ProductSeed.OtherAuthorRiverWalk;
        var authorId = city.AuthorId;
        var available = new HashSet<Guid> { city.TourId, museum.TourId, free.TourId };

        Draft = new Bundle(authorId, "Draft bundle", description, 30, [city, museum]);
        DraftWithUnavailableTour = new Bundle(authorId, "Unavailable draft", description, 15, [city, archived]);
        DraftWithConflictingOffer = new Bundle(authorId, "Conflicting draft", description, 30, [city, museum]);
        OtherAuthorsDraft = new Bundle(other.AuthorId, "Other author's draft", description, 15, [other]);

        PublishedCityAndMuseum = new Bundle(authorId, "City and museum", description, 30, [city, museum]);
        PublishedCityAndMuseum.Publish([city, museum], available);
        PublishedCityAndFree = new Bundle(authorId, "City and free walk", description, 20, [city, free]);
        PublishedCityAndFree.Publish([city, free], available);
        PublishedMuseumAndFree = new Bundle(authorId, "Museum and free walk", description, 10, [museum, free]);
        PublishedMuseumAndFree.Publish([museum, free], available);

        Archived = new Bundle(authorId, "Archived bundle", description, 20, [city, archived]);
        Archived.Publish([city, archived], new HashSet<Guid> { city.TourId, archived.TourId });
        Archived.Archive();

        Conflict = Product.ForBundle(DraftWithConflictingOffer.Id, DraftWithConflictingOffer.Name, authorId, 7);
        CityAndMuseumOffer = Product.ForBundle(PublishedCityAndMuseum.Id, PublishedCityAndMuseum.Name, authorId, 30);
        CityAndFreeOffer = Product.ForBundle(PublishedCityAndFree.Id, PublishedCityAndFree.Name, authorId, 20);
        MuseumAndFreeOffer = Product.ForBundle(PublishedMuseumAndFree.Id, PublishedMuseumAndFree.Name, authorId, 10);
        ArchivedOffer = Product.ForBundle(Archived.Id, Archived.Name, authorId, 20);
        ArchivedOffer.WithdrawFromSale();
    }

    public static Bundle[] All =>
    [
        Draft, DraftWithUnavailableTour, DraftWithConflictingOffer, OtherAuthorsDraft, PublishedCityAndMuseum,
        PublishedCityAndFree, PublishedMuseumAndFree, Archived
    ];

    public static Product[] Offers => [Conflict, CityAndMuseumOffer, CityAndFreeOffer, MuseumAndFreeOffer, ArchivedOffer];
}

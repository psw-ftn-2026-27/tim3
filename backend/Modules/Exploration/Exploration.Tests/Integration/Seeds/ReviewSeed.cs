using Exploration.Domain.Reviews;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class ReviewSeed
{
    public static readonly Review OldTownByThirdExplorerRatedFive = new(
        TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id, WellKnownUsers.ThirdExplorer, new Rating(5),
        "Odlična tura kroz stari grad, vodič priče je sjajan.",
        [new ReviewImage("https://example.com/reviews/old-town-square.jpg"), new ReviewImage("https://example.com/reviews/old-town-park.jpg")],
        new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc), 100);

    public static readonly Review OldTownBySixthExplorerRatedFour = new(
        TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id, WellKnownUsers.SixthExplorer, new Rating(4),
        "Lepa šetnja, samo je deo uz Dunav malo kraći.",
        [],
        new DateTime(2026, 11, 25, 15, 30, 0, DateTimeKind.Utc), 100);

    public static readonly Review OldTownByFourthExplorerRatedFour = new(
        TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id, WellKnownUsers.FourthExplorer, new Rating(4),
        "Zanimljivo, iako sam prošao samo prvi deo.",
        [new ReviewImage("https://example.com/reviews/old-town-street.jpg")],
        new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), 34);

    public static readonly Review OldTownBySeventhExplorerRatedTwo = new(
        TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id, WellKnownUsers.SeventhExplorer, new Rating(2),
        "Previše gužve u centru.",
        [],
        new DateTime(2026, 11, 22, 18, 0, 0, DateTimeKind.Utc), 67);

    public static readonly Review ArchivedHomesteadsBySecondExplorerRatedFive = new(
        TourSeed.ArchivedHomesteads.Id, WellKnownUsers.SecondExplorer, new Rating(5),
        "Salaši su divni, a domaćini gostoljubivi.",
        [new ReviewImage("https://example.com/reviews/homestead.jpg")],
        new DateTime(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc), 100);

    public static readonly Review ArchivedHomesteadsByFifthExplorerRatedThree = new(
        TourSeed.ArchivedHomesteads.Id, WellKnownUsers.FifthExplorer, new Rating(3),
        "Solidno, ali dosta vožnje između salaša.",
        [],
        new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc), 50);

    public static Review[] All =>
    [
        OldTownByThirdExplorerRatedFive, OldTownBySixthExplorerRatedFour, OldTownByFourthExplorerRatedFour,
        OldTownBySeventhExplorerRatedTwo, ArchivedHomesteadsBySecondExplorerRatedFive, ArchivedHomesteadsByFifthExplorerRatedThree
    ];
}

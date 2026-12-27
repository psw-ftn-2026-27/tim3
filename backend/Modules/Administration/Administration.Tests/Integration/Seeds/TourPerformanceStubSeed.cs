using Exploration.Contracts;
using Payment.Contracts;

namespace Administration.Tests.Integration.Seeds;

public sealed record TourPerformanceStub(TourRunCounts Runs, TourSales Sales);

// The tours that FakeExplorationApi and FakePaymentApi know, with what happened to them in the chosen
// period of DailySalesStubSeed, 11-20 March 2026. Nothing happened to them in any other period. The last
// one has a lower revenue than all the others, tour 02 is archived, and nobody started tour 03.
public static class TourPerformanceStubSeed
{
    public static readonly List<TourPerformanceStub> All =
    [
        Create("Tour 01", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 1, revenueInEc: 20, soldTours: 2),
        Create("Tour 02", TourPublicationStatus.Archived, startedUsers: 4, completedUsers: 2, revenueInEc: 30, soldTours: 3),
        Create("Tour 03", TourPublicationStatus.Published, startedUsers: 0, completedUsers: 0, revenueInEc: 40, soldTours: 4),
        Create("Tour 04", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 4, revenueInEc: 50, soldTours: 5),
        Create("Tour 05", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 0, revenueInEc: 60, soldTours: 6),
        Create("Tour 06", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 1, revenueInEc: 70, soldTours: 7),
        Create("Tour 07", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 2, revenueInEc: 80, soldTours: 1),
        Create("Tour 08", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 3, revenueInEc: 90, soldTours: 2),
        Create("Tour 09", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 4, revenueInEc: 100, soldTours: 3),
        Create("Tour 10", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 0, revenueInEc: 110, soldTours: 4),
        Create("Tour 11", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 1, revenueInEc: 120, soldTours: 5),
        Create("Tour 12", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 2, revenueInEc: 130, soldTours: 6),
        Create("Tour 13", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 3, revenueInEc: 140, soldTours: 7),
        Create("Tour 14", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 4, revenueInEc: 150, soldTours: 1),
        Create("Tour 15", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 0, revenueInEc: 160, soldTours: 2),
        Create("Tour 16", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 1, revenueInEc: 170, soldTours: 3),
        Create("Tour 17", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 2, revenueInEc: 180, soldTours: 4),
        Create("Tour 18", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 3, revenueInEc: 190, soldTours: 5),
        Create("Tour 19", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 4, revenueInEc: 200, soldTours: 6),
        Create("Tour 20", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 0, revenueInEc: 210, soldTours: 7),
        Create("Tour 21", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 1, revenueInEc: 220, soldTours: 1),
        Create("Tour 22", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 2, revenueInEc: 230, soldTours: 2),
        Create("Tour 23", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 3, revenueInEc: 240, soldTours: 3),
        Create("Tour 24", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 4, revenueInEc: 250, soldTours: 4),
        Create("Tour 25", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 0, revenueInEc: 260, soldTours: 5),
        Create("Tour 26", TourPublicationStatus.Published, startedUsers: 4, completedUsers: 1, revenueInEc: 9, soldTours: 6)
    ];

    public static bool IsPeriod(DateOnly from, DateOnly to)
    {
        return from == DailySalesStubSeed.FirstDayOfPeriod.Date && to == DailySalesStubSeed.LastDayOfPeriod.Date;
    }

    private static TourPerformanceStub Create(
        string name, TourPublicationStatus status, int startedUsers, int completedUsers, int revenueInEc, int soldTours)
    {
        var tourId = Guid.NewGuid();
        return new TourPerformanceStub(
            new TourRunCounts(tourId, name, status, startedUsers, completedUsers),
            new TourSales(tourId, revenueInEc, soldTours));
    }
}

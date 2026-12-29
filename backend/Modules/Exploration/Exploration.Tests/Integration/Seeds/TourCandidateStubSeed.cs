using Recommendations.Contracts;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

// What Recommendations answers, standing in for its graph. Used only by FakeRecommendationsApi; a user
// or a tour absent from here has no candidates and no paths.
// SixthExplorer gets the vineyards and a path the tourist may see. The tourist who bought the galleries
// gets the monasteries, whose only path ends with those galleries.
// For the tourist on the Strand the graph is not available. The tourist without any tour left dismissed
// them all. The tourist without available paths gets the galleries, for which only the paths are not
// available.
internal static class TourCandidateStubSeed
{
    public static readonly (Guid UserId, TourCandidateLookup Lookup)[] Candidates =
    [
        (WellKnownUsers.SixthExplorer, TourCandidateLookup.Available(
            [new CommonNextTour(TourSeed.PublishedVineyards.Id, 5), new CommonNextTour(TourSeed.PublishedMonasteries.Id, 3)],
            [TourSeed.PublishedPaidLiman.Id],
            [])),
        (TourExecutionSeed.TouristWhoBoughtTheGalleriesId, TourCandidateLookup.Available(
            [new CommonNextTour(TourSeed.PublishedMonasteries.Id, 4)], [], [])),
        (TourExecutionSeed.TouristOnTheStrandId, TourCandidateLookup.Unavailable()),
        (TourExecutionSeed.TouristWithoutAnyTourLeftId, TourCandidateLookup.Available(
            [], [], TourSeed.All.Select(tour => tour.Id).ToList())),
        (TourExecutionSeed.TouristWithoutAvailablePathsId, TourCandidateLookup.Available(
            [new CommonNextTour(TourSeed.PublishedPaidFortressGalleries.Id, 3)], [], []))
    ];

    public static readonly (Guid TourId, TourPathLookup Lookup)[] Paths =
    [
        (TourSeed.PublishedVineyards.Id, TourPathLookup.Available(
            [new TourPath(TourSeed.PublishedMonasteries.Id, TourSeed.PublishedPaidLiman.Id)])),
        (TourSeed.PublishedMonasteries.Id, TourPathLookup.Available(
            [new TourPath(TourSeed.PublishedPaidLiman.Id, TourSeed.PublishedPaidFortressGalleries.Id)])),
        (TourSeed.PublishedPaidFortressGalleries.Id, TourPathLookup.Unavailable())
    ];
}

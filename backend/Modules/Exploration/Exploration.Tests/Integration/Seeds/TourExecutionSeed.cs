using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourExecutionSeed
{
    public static readonly TourExecution ThirdExplorerActiveOnTheOldTown = new(
        WellKnownUsers.ThirdExplorer, TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id, new GeoLocation(45.2549, 19.8440));

    public static TourExecution[] All => [ThirdExplorerActiveOnTheOldTown];
}

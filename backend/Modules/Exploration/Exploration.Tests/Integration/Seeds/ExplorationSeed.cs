namespace Exploration.Tests.Integration.Seeds;

internal static class ExplorationSeed
{
    public static object[] All => [.. TourSeed.All, .. TourExecutionSeed.All, .. ReviewSeed.All, .. AudioGuideSeed.All];
}

namespace Maps.Tests.Integration.Seeds;

internal static class MapsSeed
{
    public static object[] All => [.. UserPositionSeed.All, .. NeighbourhoodSeed.All];
}

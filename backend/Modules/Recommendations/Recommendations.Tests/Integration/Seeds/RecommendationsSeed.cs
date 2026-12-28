namespace Recommendations.Tests.Integration.Seeds;

internal static class RecommendationsSeed
{
    public static object[] All => [.. RecommendationPreferencesSeed.All];
}

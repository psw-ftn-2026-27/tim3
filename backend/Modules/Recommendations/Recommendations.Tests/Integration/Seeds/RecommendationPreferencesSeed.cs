using Recommendations.Core.Preferences;
using Shared.Tests;

namespace Recommendations.Tests.Integration.Seeds;

internal static class RecommendationPreferencesSeed
{
    public static readonly RecommendationPreferences SecondExplorerWithThirdExplorerDismissed;

    static RecommendationPreferencesSeed()
    {
        SecondExplorerWithThirdExplorerDismissed = new RecommendationPreferences(WellKnownUsers.SecondExplorer);
        SecondExplorerWithThirdExplorerDismissed.DismissUser(WellKnownUsers.ThirdExplorer);
    }

    public static RecommendationPreferences[] All => [SecondExplorerWithThirdExplorerDismissed];
}

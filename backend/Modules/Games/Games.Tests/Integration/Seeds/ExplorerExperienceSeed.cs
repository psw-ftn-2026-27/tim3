using Games.Domain.ExplorerExperiences;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class ExplorerExperienceSeed
{
    public static readonly ExplorerExperience SecondExplorerWithSavedTotal;

    static ExplorerExperienceSeed()
    {
        SecondExplorerWithSavedTotal = new(WellKnownUsers.SecondExplorer, 2500);
    }

    public static ExplorerExperience[] All => [SecondExplorerWithSavedTotal];
}

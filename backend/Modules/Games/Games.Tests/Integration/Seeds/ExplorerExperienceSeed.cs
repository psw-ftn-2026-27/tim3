using Games.Domain.ExplorerExperiences;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class ExplorerExperienceSeed
{
    public static readonly ExplorerExperience SecondExplorerWithSavedTotal;
    public static readonly ExplorerExperience SixthExplorerWithSavedTotal;

    static ExplorerExperienceSeed()
    {
        SecondExplorerWithSavedTotal = new(WellKnownUsers.SecondExplorer, 2500);
        SixthExplorerWithSavedTotal = new(WellKnownUsers.SixthExplorer, 800);
    }

    public static ExplorerExperience[] All => [SecondExplorerWithSavedTotal, SixthExplorerWithSavedTotal];
}

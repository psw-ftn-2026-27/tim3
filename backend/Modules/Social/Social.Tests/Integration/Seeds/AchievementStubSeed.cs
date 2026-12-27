using Games.Contracts;
using Shared.Tests;

namespace Social.Tests.Integration.Seeds;

// The achievements each user has earned, standing in for Games' data across the contract boundary.
// Used only by FakeGamesApi.GetExplorerAchievementsAsync. FourthExplorer has XP and earned titles; a
// user absent from here has the first title and 0 XP, like the real contract answers (P4).
internal static class AchievementStubSeed
{
    public static readonly ExplorerAchievements NoXp = new("Početnik", 0, []);

    public static readonly (Guid UserId, ExplorerAchievements Achievements)[] All =
    [
        (WellKnownUsers.FourthExplorer, new ExplorerAchievements("Istraživač", 1500, ["Početnik", "Istraživač"])),
    ];
}

using Games.Domain.ExplorerClubSelections;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

// The explorer has no selection, so they can make their first one.
internal static class ExplorerClubSelectionSeed
{
    public static readonly ExplorerClubSelection SecondExplorerUnlockedInHikers = new(
        WellKnownUsers.SecondExplorer, ClubStubSeed.Hikers.ClubId, [ClubStubSeed.Hikers.ClubId],
        new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc));

    public static ExplorerClubSelection[] All => [SecondExplorerUnlockedInHikers];
}

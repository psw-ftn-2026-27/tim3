using Shared.Tests;
using Social.Contracts;

namespace Games.Tests.Integration.Seeds;

// The clubs that FakeSocialApi returns to their members.
internal static class ClubStubSeed
{
    public static readonly UserClub Hikers = new(Guid.NewGuid(), "Hikers", [WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer]);
    public static readonly UserClub Cyclists = new(Guid.NewGuid(), "Cyclists", [WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer]);
    public static readonly UserClub RowersWithoutTheExplorer = new(Guid.NewGuid(), "Rowers", [WellKnownUsers.SecondExplorer]);

    public static UserClub[] All => [Hikers, Cyclists, RowersWithoutTheExplorer];
}

using Identity.Contracts;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

// The display names standing in for Identity's data across the contract boundary. Used only by FakeIdentityApi.
internal static class DisplayNameStubSeed
{
    public static readonly UserDisplayName Explorer = new(WellKnownUsers.Explorer, "explorer");
    public static readonly UserDisplayName SecondExplorer = new(WellKnownUsers.SecondExplorer, "second.explorer");
    public static readonly UserDisplayName ThirdExplorer = new(WellKnownUsers.ThirdExplorer, "third.explorer");
    public static readonly UserDisplayName FifthExplorer = new(WellKnownUsers.FifthExplorer, "fifth.explorer");
    public static readonly UserDisplayName YesterdaysWinner = new(RacingExplorers.YesterdaysWinner, "yesterdays.winner");
    public static readonly UserDisplayName YesterdaysLoser = new(RacingExplorers.YesterdaysLoser, "yesterdays.loser");

    public static UserDisplayName[] All => [Explorer, SecondExplorer, ThirdExplorer, FifthExplorer, YesterdaysWinner, YesterdaysLoser];
}

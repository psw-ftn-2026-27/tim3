using Identity.Core;
using Shared.Tests;

namespace Social.Tests.Integration.Seeds;

// Users the suggestions need beyond IdentitySeed, which has only the first four explorers. They
// never log in, so they have no password and no role.
internal static class SuggestedUserSeed
{
    public static readonly ApplicationUser FifthExplorer = new()
    {
        Id = WellKnownUsers.FifthExplorer,
        UserName = "fifth.explorer@test.com",
        NormalizedUserName = "FIFTH.EXPLORER@TEST.COM"
    };

    public static readonly ApplicationUser SixthExplorer = new()
    {
        Id = WellKnownUsers.SixthExplorer,
        UserName = "sixth.explorer@test.com",
        NormalizedUserName = "SIXTH.EXPLORER@TEST.COM"
    };

    public static readonly ApplicationUser SeventhExplorer = new()
    {
        Id = WellKnownUsers.SeventhExplorer,
        UserName = "seventh.explorer@test.com",
        NormalizedUserName = "SEVENTH.EXPLORER@TEST.COM"
    };

    public static readonly ApplicationUser EighthExplorer = new()
    {
        Id = WellKnownUsers.EighthExplorer,
        UserName = "eighth.explorer@test.com",
        NormalizedUserName = "EIGHTH.EXPLORER@TEST.COM"
    };

    public static readonly ApplicationUser NinthExplorer = new()
    {
        Id = WellKnownUsers.NinthExplorer,
        UserName = "ninth.explorer@test.com",
        NormalizedUserName = "NINTH.EXPLORER@TEST.COM"
    };

    public static object[] All => [FifthExplorer, SixthExplorer, SeventhExplorer, EighthExplorer, NinthExplorer];
}

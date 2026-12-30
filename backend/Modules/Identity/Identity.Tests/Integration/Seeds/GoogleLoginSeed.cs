using Microsoft.AspNetCore.Identity;
using Shared.Tests;

namespace Identity.Tests.Integration.Seeds;

internal static class GoogleLoginSeed
{
    public static readonly IdentityUserLogin<Guid> SecondExplorerLinked = new()
    {
        LoginProvider = "Google",
        ProviderKey = "google-second-explorer",
        ProviderDisplayName = "Google",
        UserId = WellKnownUsers.SecondExplorer
    };

    public static object[] All => [SecondExplorerLinked];
}

using Identity.Core;
using Microsoft.AspNetCore.Identity;
using Shared.Tests;
using Shared.Tests.Seeds;

namespace Identity.Tests.Integration.Seeds;

// Only Identity needs an administrator as a stored user, so the account is not among the shared seeds.
// It has no password, because no test logs in with it.
internal static class AdministratorSeed
{
    public static readonly ApplicationUser Administrator = new()
    {
        Id = WellKnownUsers.Administrator,
        UserName = "administrator@test.com",
        NormalizedUserName = "ADMINISTRATOR@TEST.COM",
        Email = "administrator@test.com",
        NormalizedEmail = "ADMINISTRATOR@TEST.COM",
        EmailConfirmed = true,
        SecurityStamp = "e9b2d6a4-7c1f-4e3b-8a5d-6f0c9d2b1e78"
    };

    public static readonly IdentityUserRole<Guid> AdministratorRole = new() { UserId = WellKnownUsers.Administrator, RoleId = RoleSeed.Administrator.Id };

    public static object[] All => [Administrator, AdministratorRole];
}

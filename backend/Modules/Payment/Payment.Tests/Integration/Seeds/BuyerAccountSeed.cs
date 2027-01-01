using Identity.Core;
using Microsoft.AspNetCore.Identity;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

/// <summary>
/// The Identity accounts of every user who buys in a Payment test. Only a confirmed account may buy,
/// so a buyer missing from this list would be rejected for that reason instead of the tested one.
/// The first four users are the demo accounts that Identity makes in the Development host.
/// </summary>
internal static class BuyerAccountSeed
{
    private static readonly IdentityRole<Guid> ExplorerRole = new("explorer") { Id = Guid.NewGuid(), NormalizedName = "EXPLORER" };

    private static readonly ApplicationUser[] Accounts =
    [
        new() { Id = GiftCardSeed.DemoAdministratorId, UserName = "admin1@explorer.dev", NormalizedUserName = "ADMIN1@EXPLORER.DEV", EmailConfirmed = true },
        new() { Id = GiftCardSeed.DemoExplorerId, UserName = "explorer1@explorer.dev", NormalizedUserName = "EXPLORER1@EXPLORER.DEV", EmailConfirmed = true },
        new() { Id = GiftCardSeed.SecondDemoExplorerId, UserName = "explorer2@explorer.dev", NormalizedUserName = "EXPLORER2@EXPLORER.DEV", EmailConfirmed = true },
        new() { Id = GiftCardSeed.ThirdDemoExplorerId, UserName = "explorer3@explorer.dev", NormalizedUserName = "EXPLORER3@EXPLORER.DEV", EmailConfirmed = true },
        new() { Id = TrialSeed.BuyerTryingRiverWalkId, UserName = "trial-buyer@test.com", NormalizedUserName = "TRIAL-BUYER@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.Explorer, UserName = "first@test.com", NormalizedUserName = "FIRST@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.SecondExplorer, UserName = "second@test.com", NormalizedUserName = "SECOND@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.ThirdExplorer, UserName = "third@test.com", NormalizedUserName = "THIRD@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.FourthExplorer, UserName = "fourth@test.com", NormalizedUserName = "FOURTH@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.FifthExplorer, UserName = "fifth@test.com", NormalizedUserName = "FIFTH@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.SixthExplorer, UserName = "sixth@test.com", NormalizedUserName = "SIXTH@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.SeventhExplorer, UserName = "seventh@test.com", NormalizedUserName = "SEVENTH@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.EighthExplorer, UserName = "eighth@test.com", NormalizedUserName = "EIGHTH@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.NinthExplorer, UserName = "ninth@test.com", NormalizedUserName = "NINTH@TEST.COM", EmailConfirmed = true },
        new() { Id = WellKnownUsers.UnconfirmedExplorer, UserName = "unconfirmed@test.com", NormalizedUserName = "UNCONFIRMED@TEST.COM", EmailConfirmed = false },
        .. SubscriptionSeed.BuyerIdsWithAccounts.Select(id => new ApplicationUser
        {
            Id = id, UserName = $"subscriber-{id}@test.com", NormalizedUserName = $"SUBSCRIBER-{id}@TEST.COM", EmailConfirmed = true
        })
    ];

    // Everyone except the administrator is an explorer.
    private static IdentityUserRole<Guid>[] Roles => Accounts
        .Where(account => account.Id != GiftCardSeed.DemoAdministratorId)
        .Select(account => new IdentityUserRole<Guid> { UserId = account.Id, RoleId = ExplorerRole.Id })
        .ToArray();

    public static object[] All => [ExplorerRole, .. Accounts, .. Roles];
}

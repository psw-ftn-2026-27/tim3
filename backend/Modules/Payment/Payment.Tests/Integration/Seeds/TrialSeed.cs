using Payment.Domain.Trials;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class TrialSeed
{
    public static readonly Trial ExplorerExpiredTrialOfRiverWalk = new(
        WellKnownUsers.Explorer, ProductSeed.OtherAuthorRiverWalk.TourId, 1, new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static Trial[] All => [ExplorerExpiredTrialOfRiverWalk];
}

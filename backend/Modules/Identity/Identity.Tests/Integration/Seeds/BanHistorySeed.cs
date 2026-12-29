using Identity.Core.BanHistories;
using Shared.Tests;

namespace Identity.Tests.Integration.Seeds;

internal static class BanHistorySeed
{
    public static readonly BanHistory ThirdExplorerBannedPermanently;
    public static readonly BanHistory FourthExplorerWithExpiredBan;
    public static readonly BanHistory UnconfirmedExplorerBannedAgainAfterLift;

    public static readonly BanHistory[] All;

    static BanHistorySeed()
    {
        ThirdExplorerBannedPermanently = new BanHistory(WellKnownUsers.ThirdExplorer);
        ThirdExplorerBannedPermanently.Ban(
            false, BanDuration.Permanent, "Fraud", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-2));
        FourthExplorerWithExpiredBan = new BanHistory(WellKnownUsers.FourthExplorer);
        FourthExplorerWithExpiredBan.Ban(
            false, BanDuration.SevenDays, "Spam", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-8));
        UnconfirmedExplorerBannedAgainAfterLift = new BanHistory(WellKnownUsers.UnconfirmedExplorer);
        UnconfirmedExplorerBannedAgainAfterLift.Ban(
            false, BanDuration.Permanent, "Spam", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-5));
        UnconfirmedExplorerBannedAgainAfterLift.Lift(WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-4));
        UnconfirmedExplorerBannedAgainAfterLift.Ban(
            false, BanDuration.ThirtyDays, "Insults in a chat", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-3));

        All = [ThirdExplorerBannedPermanently, FourthExplorerWithExpiredBan, UnconfirmedExplorerBannedAgainAfterLift];
    }
}

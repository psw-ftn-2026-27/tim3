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
            new BanDecision(BanDuration.Permanent, "Fraud", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-2)), false);
        FourthExplorerWithExpiredBan = new BanHistory(WellKnownUsers.FourthExplorer);
        FourthExplorerWithExpiredBan.Ban(
            new BanDecision(BanDuration.SevenDays, "Spam", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-8)), false);
        UnconfirmedExplorerBannedAgainAfterLift = new BanHistory(WellKnownUsers.UnconfirmedExplorer);
        UnconfirmedExplorerBannedAgainAfterLift.Ban(
            new BanDecision(BanDuration.Permanent, "Spam", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-5)), false);
        UnconfirmedExplorerBannedAgainAfterLift.Lift(WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-4));
        UnconfirmedExplorerBannedAgainAfterLift.Ban(
            new BanDecision(BanDuration.ThirtyDays, "Insults in a chat", WellKnownUsers.Administrator, DateTime.UtcNow.AddDays(-3)), false);

        All = [ThirdExplorerBannedPermanently, FourthExplorerWithExpiredBan, UnconfirmedExplorerBannedAgainAfterLift];
    }
}

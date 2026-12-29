using Identity.Core.Sessions;
using Shared.Tests;

namespace Identity.Tests.Integration.Seeds;

internal static class SessionSeed
{
    public const string LaptopUsedToken = "explorer-laptop-used-token";
    public const string LaptopToken = "explorer-laptop-token";
    public const string PhoneToken = "explorer-phone-token";
    public const string SecondExplorerToken = "second-explorer-token";
    public const string ExpiredToken = "expired-token";
    public const string StartedDuringBanToken = "started-during-ban-token";
    public const string EndedByBanToken = "ended-by-ban-token";
    public const string PasswordChangedToken = "password-changed-token";
    public const string StartedAfterExpiredBanToken = "started-after-expired-ban-token";

    public static readonly Session ExplorerOnLaptopRefreshedAnHourAgo;
    public static readonly Session ExplorerOnPhone;
    public static readonly Session SecondExplorerActive;
    public static readonly Session SecondExplorerExpired;
    // The user is banned (BanHistorySeed), but the ban did not end this session.
    public static readonly Session ThirdExplorerStartedDuringBan;
    public static readonly Session ThirdExplorerEndedByBan;
    public static readonly Session FourthExplorerEndedByNewPassword;
    public static readonly Session FourthExplorerStartedAfterExpiredBan;

    public static readonly Session[] All;

    static SessionSeed()
    {
        ExplorerOnLaptopRefreshedAnHourAgo = new Session(
            WellKnownUsers.Explorer, RefreshTokenSecret.Hash(LaptopUsedToken), DateTime.UtcNow.AddDays(-1));
        ExplorerOnLaptopRefreshedAnHourAgo.Refresh(RefreshTokenSecret.Hash(LaptopUsedToken),
            RefreshTokenSecret.Hash(LaptopToken), DateTime.UtcNow.AddHours(-1));
        ExplorerOnPhone = new Session(
            WellKnownUsers.Explorer, RefreshTokenSecret.Hash(PhoneToken), DateTime.UtcNow.AddDays(-1));
        SecondExplorerActive = new Session(
            WellKnownUsers.SecondExplorer, RefreshTokenSecret.Hash(SecondExplorerToken), DateTime.UtcNow.AddDays(-1));
        SecondExplorerExpired = new Session(
            WellKnownUsers.SecondExplorer, RefreshTokenSecret.Hash(ExpiredToken), DateTime.UtcNow.AddDays(-8));
        ThirdExplorerStartedDuringBan = new Session(
            WellKnownUsers.ThirdExplorer, RefreshTokenSecret.Hash(StartedDuringBanToken), DateTime.UtcNow.AddDays(-2));
        ThirdExplorerEndedByBan = new Session(
            WellKnownUsers.ThirdExplorer, RefreshTokenSecret.Hash(EndedByBanToken), DateTime.UtcNow.AddDays(-3));
        ThirdExplorerEndedByBan.End(SessionEndReason.Banned, DateTime.UtcNow.AddDays(-2));
        FourthExplorerEndedByNewPassword = new Session(
            WellKnownUsers.FourthExplorer, RefreshTokenSecret.Hash(PasswordChangedToken), DateTime.UtcNow.AddDays(-1));
        FourthExplorerEndedByNewPassword.End(SessionEndReason.PasswordChanged, DateTime.UtcNow.AddHours(-1));
        FourthExplorerStartedAfterExpiredBan = new Session(
            WellKnownUsers.FourthExplorer, RefreshTokenSecret.Hash(StartedAfterExpiredBanToken), DateTime.UtcNow.AddHours(-1));

        All = [ExplorerOnLaptopRefreshedAnHourAgo, ExplorerOnPhone, SecondExplorerActive, SecondExplorerExpired,
            ThirdExplorerStartedDuringBan, ThirdExplorerEndedByBan, FourthExplorerEndedByNewPassword,
            FourthExplorerStartedAfterExpiredBan];
    }
}

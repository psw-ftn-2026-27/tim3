namespace Administration.Tests.Integration.Seeds;

public sealed record ClubOuting(string Club, DateOnly Date);

// The club outings that FakeSocialApi counts. The periods are those of DailySalesStubSeed: the
// chosen one is 11-20 March 2026, and the previous one 1-10 March 2026.
public static class ClubOutingStubSeed
{
    public static readonly ClubOuting HikersInPreviousPeriod = new("Hikers", new DateOnly(2026, 3, 5));
    public static readonly ClubOuting CyclistsInPreviousPeriod = new("Cyclists", new DateOnly(2026, 3, 5));
    public static readonly ClubOuting HikersOnFirstDay = new("Hikers", new DateOnly(2026, 3, 11));
    public static readonly ClubOuting HikersOnLastDay = new("Hikers", new DateOnly(2026, 3, 20));

    public static readonly List<ClubOuting> All =
    [
        HikersInPreviousPeriod,
        CyclistsInPreviousPeriod,
        HikersOnFirstDay,
        HikersOnLastDay
    ];
}

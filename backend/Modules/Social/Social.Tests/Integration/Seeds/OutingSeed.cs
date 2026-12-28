using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Social.Domain.Outings;

namespace Social.Tests.Integration.Seeds;

// Walkers has an outing scheduled by Explorer, the owner, departing three days from today in Serbia,
// with a parcel for today and each of the next two days. Cyclists has an outing scheduled three days
// ago by Explorer, the owner, departing today. No other club has an outing.
internal static class OutingSeed
{
    public static readonly Outing WalkersOutingInThreeDays;
    public static readonly Outing CyclistsOutingDepartingToday;

    static OutingSeed()
    {
        var today = ChronicleEntryDetails.TodayInSerbia();

        WalkersOutingInThreeDays = new(ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id, WellKnownUsers.Explorer,
            new OutingDetails("Tajna šetnja", today.AddDays(3), "Kod Gradske kuće", new TimeOnly(9, 30), "Udobne cipele i vodu", "Vrdnička kula"),
            [
                new OutingParcel(today, new Puzzle(PuzzleKind.Question, "Koliko kapija ima Petrovaradinska tvrđava?", ["dvanaest", "12"])),
                new OutingParcel(today.AddDays(1), new Puzzle(PuzzleKind.ScrambledLetters, "AKLU", ["kula"])),
                new OutingParcel(today.AddDays(2), new Puzzle(PuzzleKind.Riddle, "Visoka sam, a nisam drvo.", ["kula"]))
            ],
            today);

        CyclistsOutingDepartingToday = new(ClubSeed.CyclistsWithAMemberAndAPendingRequest.Id, WellKnownUsers.Explorer,
            new OutingDetails("Vožnja uz Dunav", today, "Kod Varadinskog mosta", new TimeOnly(8, 0), "Kacigu i užinu", "Sremski Karlovci"),
            [
                new OutingParcel(today.AddDays(-3), new Puzzle(PuzzleKind.Question, "Koliko mostova ima Novi Sad?", ["tri", "3"])),
                new OutingParcel(today.AddDays(-2), new Puzzle(PuzzleKind.ScrambledLetters, "VARKOCI", ["karlovci"])),
                new OutingParcel(today.AddDays(-1), new Puzzle(PuzzleKind.Riddle, "Ima česmu sa četiri lava.", ["karlovci"]))
            ],
            today.AddDays(-3));
    }

    public static Outing[] All => [WalkersOutingInThreeDays, CyclistsOutingDepartingToday];
}

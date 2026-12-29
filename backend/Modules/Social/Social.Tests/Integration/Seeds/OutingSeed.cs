using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Social.Domain.Outings;

namespace Social.Tests.Integration.Seeds;

// Walkers has an outing scheduled by Explorer, the owner, departing three days from today in Serbia,
// with a parcel for today and each of the next two days. Cyclists has an outing scheduled three days
// ago by Explorer, the owner, departing today. Walkers also has three past outings: one that departed a
// week ago, scheduled by SecondExplorer, the moderator, and awaiting its wrap-up; one that departed two
// weeks ago, scheduled by Explorer and already recorded in the chronicle; and one that would have departed
// a month ago, scheduled by Explorer and cancelled. Rowers has an outing scheduled by FifthExplorer, the
// owner, departing three days from today. No other club has an outing.
internal static class OutingSeed
{
    public static readonly Outing WalkersOutingInThreeDays;
    public static readonly Outing CyclistsOutingDepartingToday;
    public static readonly Outing WalkersOutingLastWeekAwaitingWrapUp;
    public static readonly Outing WalkersOutingTwoWeeksAgoInTheChronicle;
    public static readonly Outing WalkersOutingLastMonthCancelled;
    public static readonly Outing RowersOutingInThreeDays;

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

        WalkersOutingLastWeekAwaitingWrapUp = new(ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id, WellKnownUsers.SecondExplorer,
            new OutingDetails("Tajna šetnja Fruškom gorom", today.AddDays(-7), "Kod Gradske kuće", new TimeOnly(9, 0), "Planinarske cipele", "Stražilovo"),
            [
                new OutingParcel(today.AddDays(-10), new Puzzle(PuzzleKind.Question, "Koji pesnik je sahranjen na Stražilovu?", ["Branko Radičević", "Branko"])),
                new OutingParcel(today.AddDays(-9), new Puzzle(PuzzleKind.ScrambledLetters, "VOLIŽARTS", ["Stražilovo"])),
                new OutingParcel(today.AddDays(-8), new Puzzle(PuzzleKind.Riddle, "Pesnik je pisao o njemu, a ono je brdo.", ["Stražilovo"]))
            ],
            today.AddDays(-10));

        WalkersOutingTwoWeeksAgoInTheChronicle = new(ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id, WellKnownUsers.Explorer,
            new OutingDetails("Tajna šetnja Dunavom", today.AddDays(-14), "Kod Varadinskog mosta", new TimeOnly(10, 0), "Vodu i kapu", "Ribarsko ostrvo"),
            [
                new OutingParcel(today.AddDays(-17), new Puzzle(PuzzleKind.Question, "Koja reka teče kroz Novi Sad?", ["Dunav"])),
                new OutingParcel(today.AddDays(-16), new Puzzle(PuzzleKind.ScrambledLetters, "VORTOS", ["ostrvo"])),
                new OutingParcel(today.AddDays(-15), new Puzzle(PuzzleKind.Riddle, "Okruženo vodom, a nije brod.", ["ostrvo"]))
            ],
            today.AddDays(-17));

        WalkersOutingLastMonthCancelled = new(ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id, WellKnownUsers.Explorer,
            new OutingDetails("Tajna šetnja po kiši", today.AddDays(-30), "Kod Gradske kuće", new TimeOnly(9, 0), "Kišobran", "Kamenički park"),
            [
                new OutingParcel(today.AddDays(-33), new Puzzle(PuzzleKind.Question, "Koliko je star Kamenički park?", ["dvesta", "200"])),
                new OutingParcel(today.AddDays(-32), new Puzzle(PuzzleKind.ScrambledLetters, "KARP", ["park"])),
                new OutingParcel(today.AddDays(-31), new Puzzle(PuzzleKind.Riddle, "Ima drveće, a nije šuma.", ["park"]))
            ],
            today.AddDays(-33));
        WalkersOutingLastMonthCancelled.Cancel(today.AddDays(-32));

        RowersOutingInThreeDays = new(ClubSeed.RowersWithAMember.Id, WellKnownUsers.FifthExplorer,
            new OutingDetails("Tajno veslanje", today.AddDays(3), "Kod Štranda", new TimeOnly(8, 30), "Prsluk i vodu", "Ribarac"),
            [
                new OutingParcel(today, new Puzzle(PuzzleKind.Question, "Koja reka teče kroz Novi Sad?", ["Dunav"])),
                new OutingParcel(today.AddDays(1), new Puzzle(PuzzleKind.ScrambledLetters, "SOLVE", ["veslo"])),
                new OutingParcel(today.AddDays(2), new Puzzle(PuzzleKind.Riddle, "Pluta, a nije riba.", ["čamac"]))
            ],
            today);
    }

    public static Outing[] All =>
    [
        WalkersOutingInThreeDays,
        CyclistsOutingDepartingToday,
        WalkersOutingLastWeekAwaitingWrapUp,
        WalkersOutingTwoWeeksAgoInTheChronicle,
        WalkersOutingLastMonthCancelled,
        RowersOutingInThreeDays
    ];
}

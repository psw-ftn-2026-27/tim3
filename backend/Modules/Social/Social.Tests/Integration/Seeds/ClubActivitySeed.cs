using Shared.Tests;
using Social.Domain.ChronicleEntries;

namespace Social.Tests.Integration.Seeds;

// Not part of SocialSeed.All: the test of the active club counts seeds only these entries. Walkers
// went out on two days of one week in November, Hikers once later that month.
internal static class ClubActivitySeed
{
    public static readonly ChronicleEntry WalkersOnTuesday =
        Outing(ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id, new DateOnly(2026, 11, 3));

    public static readonly ChronicleEntry WalkersOnThursday =
        Outing(ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id, new DateOnly(2026, 11, 5));

    public static readonly ChronicleEntry HikersLaterThatMonth = Outing(ClubSeed.Hikers.Id, new DateOnly(2026, 11, 20));

    public static ChronicleEntry[] All => [WalkersOnTuesday, WalkersOnThursday, HikersLaterThatMonth];

    private static ChronicleEntry Outing(Guid clubId, DateOnly date) => new(clubId, WellKnownUsers.Explorer, null,
        new ChronicleEntryDetails("Klupski izlazak", date, "Fruška gora", "Redovan izlazak kluba.", [], [WellKnownUsers.Explorer],
            new EntryKindAndPlacement(EntryKind.Outing, null)));
}

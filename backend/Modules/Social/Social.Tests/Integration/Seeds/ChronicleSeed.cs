using Shared.Tests;
using Social.Domain.ChronicleEntries;

namespace Social.Tests.Integration.Seeds;

// All entries belong to Walkers. The autumn walk is by SecondExplorer, a moderator, and lists
// FourthExplorer, who was a member then and has since been removed from the club. The spring
// walk, a year earlier, and the summer walk are by Explorer, the owner. The orienteering race is
// the only competition, also by SecondExplorer; the other entries are outings. The river walk is by
// Explorer and was recorded from the wrap-up of the Walkers outing of two weeks ago.
internal static class ChronicleSeed
{
    public static readonly ChronicleEntry AutumnWalkByTheModeratorWithAFormerMember;
    public static readonly ChronicleEntry SummerWalkByTheOwner;
    public static readonly ChronicleEntry SpringWalkByTheOwnerAYearEarlier;
    public static readonly ChronicleEntry OrienteeringRaceInSecondPlaceByTheModerator;
    public static readonly ChronicleEntry RiverWalkRecordedFromTheOutingOfTwoWeeksAgo;

    static ChronicleSeed()
    {
        var walkers = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;

        AutumnWalkByTheModeratorWithAFormerMember = new(walkers.Id, WellKnownUsers.SecondExplorer, null, new ChronicleEntryDetails("Jesenja šetnja tvrđavom",
            new DateOnly(2026, 10, 12), "Petrovaradinska tvrđava", "Obišli smo podzemne galerije i sat sa obrnutim kazaljkama.",
            ["/api/media/images/jesen-tvrdjava.jpg"], [WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer],
            new EntryKindAndPlacement(EntryKind.Outing, null)));

        SummerWalkByTheOwner = new(walkers.Id, WellKnownUsers.Explorer, null, new ChronicleEntryDetails("Letnja šetnja kejom",
            new DateOnly(2026, 7, 4), "Sunčani kej", "Večernja šetnja kejom do Štranda.",
            [], [WellKnownUsers.SecondExplorer], new EntryKindAndPlacement(EntryKind.Outing, null)));

        SpringWalkByTheOwnerAYearEarlier = new(walkers.Id, WellKnownUsers.Explorer, null, new ChronicleEntryDetails("Prolećna šetnja Fruškom gorom",
            new DateOnly(2025, 4, 5), "Stražilovo", "Prva šetnja kluba, od Sremskih Karlovaca do Stražilova.",
            ["/api/media/images/strazilovo-1.jpg", "/api/media/images/strazilovo-2.jpg"], [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer],
            new EntryKindAndPlacement(EntryKind.Outing, null)));

        OrienteeringRaceInSecondPlaceByTheModerator = new(walkers.Id, WellKnownUsers.SecondExplorer, null, new ChronicleEntryDetails("Orijentiring na Fruškoj gori",
            new DateOnly(2026, 9, 19), "Iriški venac", "Klupska ekipa je stigla druga na trci orijentiringa.",
            [], [WellKnownUsers.ThirdExplorer], new EntryKindAndPlacement(EntryKind.Competition, Placement.SecondPlace)));

        var riverOuting = OutingSeed.WalkersOutingTwoWeeksAgoInTheChronicle;
        RiverWalkRecordedFromTheOutingOfTwoWeeksAgo = new(walkers.Id, WellKnownUsers.Explorer, riverOuting.Id, new ChronicleEntryDetails(riverOuting.Details.Title,
            riverOuting.Details.DepartureDate, riverOuting.Details.Destination, "Šetali smo do Ribarskog ostrva i nazad uz Dunav.",
            [], [WellKnownUsers.ThirdExplorer], new EntryKindAndPlacement(EntryKind.Outing, null)));
    }

    public static ChronicleEntry[] All =>
    [
        AutumnWalkByTheModeratorWithAFormerMember,
        SummerWalkByTheOwner,
        SpringWalkByTheOwnerAYearEarlier,
        OrienteeringRaceInSecondPlaceByTheModerator,
        RiverWalkRecordedFromTheOutingOfTwoWeeksAgo
    ];
}

using Games.Domain.Chains;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;

namespace Games.Tests.Integration.Seeds;

internal static class LocationChallengeSeed
{
    public static readonly LocationChallenge SecretsOfTheFortress = new("Tajne tvrđave", new Location(45.2517, 19.8634), 300,
        [new HiddenPoint("/api/media/images/sat-na-tvrdjavi.jpg", new Location(45.2524, 19.8619)),
         new HiddenPoint("/api/media/images/kapija.jpg", new Location(45.2509, 19.8641))]);
    public static readonly LocationChallenge CornersOfTheOldTown = new("Kutci starog grada", new Location(45.2551, 19.8451), 150,
        [new HiddenPoint("/api/media/images/katedrala.jpg", new Location(45.2554, 19.8450))]);
    public static readonly LocationChallenge NoviSadWeekChainHiddenSquares = new("Skriveni trgovi", new Location(45.2551, 19.8451), 200,
        [new HiddenPoint("/api/media/images/trg-galerija.jpg", new Location(45.2563, 19.8467))],
        new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id));

    public static readonly LocationChallenge CroatiaMonthChainOldTownOfSplit = new("Stari grad Split", new Location(43.5081, 16.4402), 200,
        [new HiddenPoint("/api/media/images/dioklecijanova-palata.jpg", new Location(43.5083, 16.4400))],
        new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftCroatiaMonthWithChain.Id));
    public static readonly LocationChallenge CroatiaMonthChainZagrebUpperTown = new("Gornji grad Zagreb", new Location(45.8150, 15.9735), 200,
        [new HiddenPoint("/api/media/images/crkva-svetog-marka.jpg", new Location(45.8163, 15.9734))],
        new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftCroatiaMonthWithChain.Id));
    public static readonly LocationChallenge HungaryMonthChainBudapestBridges = new("Budimpeštanski mostovi", new Location(47.4979, 19.0402), 250,
        [new HiddenPoint("/api/media/images/lancani-most.jpg", new Location(47.4991, 19.0436))],
        new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.PublishedCurrentHungaryMonth.Id));
    public static readonly LocationChallenge HungaryMonthChainLakeBalaton = new("Obala Balatona", new Location(46.9062, 17.8890), 250,
        [new HiddenPoint("/api/media/images/balaton.jpg", new Location(46.9070, 17.8900))],
        new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.PublishedCurrentHungaryMonth.Id));
    public static readonly LocationChallenge BelgradeWeekChainKalemegdan = new("Kalemegdan", new Location(44.8231, 20.4500), 150,
        [new HiddenPoint("/api/media/images/pobednik.jpg", new Location(44.8233, 20.4472))],
        new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.PublishedExpiredBelgradeWeek.Id));
    public static readonly LocationChallenge BelgradeWeekChainSkadarlija = new("Skadarlija", new Location(44.8178, 20.4656), 150,
        [new HiddenPoint("/api/media/images/skadarlija.jpg", new Location(44.8175, 20.4662))],
        new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.PublishedExpiredBelgradeWeek.Id));
    public static readonly LocationChallenge IndividualRaceChainHiddenFountains = new("Skrivene česme", new Location(45.2028, 19.9337), 0,
        [new HiddenPoint("/api/media/images/cetiri-lava.jpg", new Location(45.2031, 19.9341))],
        new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftIndividualRaceWithChain.Id));
    public static readonly LocationChallenge PublishableRaceChainHiddenBridges = new("Skriveni mostovi", new Location(45.3816, 20.3897), 0,
        [new HiddenPoint("/api/media/images/suvi-most.jpg", new Location(45.3822, 20.3905))],
        new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftIndividualRaceWithPublishableChain.Id));
    public static readonly LocationChallenge StartableLobbyRaceChainHiddenLighthouses = new("Skriveni svetionici", new Location(44.8708, 20.6403), 0,
        [new HiddenPoint("/api/media/images/svetionik.jpg", new Location(44.8712, 20.6398))],
        new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveIndividualRaceWithStartableLobby.Id));
    public static readonly LocationChallenge EmptyLobbyRaceChainHiddenDomes = new("Skrivene kupole", new Location(47.4979, 19.0402), 0,
        [new HiddenPoint("/api/media/images/kupola.jpg", new Location(47.4985, 19.0410))],
        new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveIndividualRaceWithEmptyLobby.Id));
    public static readonly LocationChallenge ApatinRaceChainHiddenBoats = new("Skriveni čamci", new Location(45.6711, 18.9847), 0,
        [new HiddenPoint("/api/media/images/camac.jpg", new Location(45.6720, 18.9850))],
        new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveApatinRace.Id));
    public static readonly LocationChallenge BecejRaceChainHiddenLocks = new("Skrivene ustave", new Location(45.6163, 20.0335), 0,
        [new HiddenPoint("/api/media/images/ustava.jpg", new Location(45.6170, 20.0340))],
        new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveBecejRace.Id));

    public static readonly LocationChallenge ConquestCourtyardsInOldTown;
    public static readonly LocationChallenge ConquestMonasteriesOutsideNeighbourhoods;

    static LocationChallengeSeed()
    {
        ConquestCourtyardsInOldTown = new("Skrivena dvorišta", new Location(45.2570, 19.8460), 120,
            [new HiddenPoint("/api/media/images/dvoriste.jpg", new Location(45.2573, 19.8464))]);
        ConquestCourtyardsInOldTown.UseForConquest();

        ConquestMonasteriesOutsideNeighbourhoods = new("Fruškogorski manastiri", new Location(45.1210, 19.8600), 220,
            [new HiddenPoint("/api/media/images/manastir.jpg", new Location(45.1214, 19.8606))]);
        ConquestMonasteriesOutsideNeighbourhoods.UseForConquest();
    }

    public static LocationChallenge[] All => [SecretsOfTheFortress, CornersOfTheOldTown, NoviSadWeekChainHiddenSquares,
        CroatiaMonthChainOldTownOfSplit, CroatiaMonthChainZagrebUpperTown, HungaryMonthChainBudapestBridges, HungaryMonthChainLakeBalaton,
        BelgradeWeekChainKalemegdan, BelgradeWeekChainSkadarlija, IndividualRaceChainHiddenFountains, PublishableRaceChainHiddenBridges,
        ConquestCourtyardsInOldTown, ConquestMonasteriesOutsideNeighbourhoods,
        StartableLobbyRaceChainHiddenLighthouses, EmptyLobbyRaceChainHiddenDomes, ApatinRaceChainHiddenBoats, BecejRaceChainHiddenLocks];
}

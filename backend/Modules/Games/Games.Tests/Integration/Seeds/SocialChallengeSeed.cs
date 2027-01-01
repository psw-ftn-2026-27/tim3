using Games.Domain.Chains;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;

namespace Games.Tests.Integration.Seeds;

internal static class SocialChallengeSeed
{
    public static readonly SocialChallenge SunsetOnTheFortress = new("Zalazak na tvrđavi", new ActivePeriod(new TimeOnly(18, 0), new TimeOnly(20, 30)), new Gathering(5, 10), new Completion(300, "Bravo, zajedno ste dočekali zalazak sunca!"), new Location(45.2517, 19.8616));
    public static readonly SocialChallenge MidnightOnTheBridge = new("Ponoć na mostu", new ActivePeriod(new TimeOnly(22, 0), new TimeOnly(2, 0)), new Gathering(2, 3), new Completion(0, "Hvala na druženju posle ponoći!"), new Location(45.2560, 19.8580));
    public static readonly SocialChallenge DawnOnTheBeachWithoutLocation = new("Svitanje na Štrandu", new ActivePeriod(new TimeOnly(5, 0), new TimeOnly(6, 30)), new Gathering(3, 5), new Completion(100, "Dobro jutro sa Štranda!"), null);
    public static readonly SocialChallenge PublishedNoonOnTheSquare;
    public static readonly SocialChallenge RetiredMorningOnTheQuay;
    public static readonly SocialChallenge ArchivedPicnicInThePark;
    public static readonly SocialChallenge DraftNoviSadWeekChainGatheringOnTheQuay;
    public static readonly SocialChallenge DraftSuboticaWeekChainGatheringWithoutLocation;
    public static readonly SocialChallenge PublishedHungaryMonthChainGatheringOnTheChainBridge;
    public static readonly SocialChallenge DraftTeamRaceChainGatheringOfFour = new("Okupljanje na Iriškom vencu", new ActivePeriod(new TimeOnly(9, 0), new TimeOnly(18, 0)), new Gathering(4, 10), new Completion(0, "Vrh je vaš!"), new Location(45.1580, 19.8620), new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftTeamRaceWithChain.Id));
    public static readonly SocialChallenge DraftUnpublishableRaceChainGatheringAtTheTower = new("Okupljanje kod Vršačke kule", new ActivePeriod(new TimeOnly(9, 0), new TimeOnly(18, 0)), new Gathering(3, 10), new Completion(0, "Ekipa je na okupu!"), new Location(45.1230, 21.3270), new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftTeamRaceWithUnpublishableChain.Id));
    public static readonly SocialChallenge DraftUnpublishableRaceChainGatheringWithoutLocation = new("Okupljanje u vinogradu", new ActivePeriod(new TimeOnly(9, 0), new TimeOnly(18, 0)), new Gathering(3, 10), new Completion(0, "Ekipa je na okupu!"), null, new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftTeamRaceWithUnpublishableChain.Id));
    public static readonly SocialChallenge PublishedActiveRaceChainGathering;
    public static readonly SocialChallenge PublishedRetiredRaceChainGathering;
    public static readonly SocialChallenge PublishedLobbyRaceChainGathering;
    public static readonly SocialChallenge PublishedKulaRaceChainGathering;

    static SocialChallengeSeed()
    {
        PublishedNoonOnTheSquare = new("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)), new Gathering(6, 10), new Completion(200, "Podne je vaše!"), new Location(45.2551, 19.8452));
        PublishedNoonOnTheSquare.Publish();

        RetiredMorningOnTheQuay = new("Jutro na keju", new ActivePeriod(new TimeOnly(7, 0), new TimeOnly(9, 0)), new Gathering(4, 5), new Completion(150, "Dobro jutro, ekipo!"), new Location(45.2522, 19.8622));
        RetiredMorningOnTheQuay.Publish();
        RetiredMorningOnTheQuay.Retire();

        ArchivedPicnicInThePark = new("Piknik u Dunavskom parku", new ActivePeriod(new TimeOnly(15, 0), new TimeOnly(18, 0)), new Gathering(8, 12), new Completion(400, "Hvala na pikniku!"), new Location(45.2548, 19.8512));
        ArchivedPicnicInThePark.Publish();
        ArchivedPicnicInThePark.Archive();

        DraftNoviSadWeekChainGatheringOnTheQuay = new("Okupljanje na keju", new ActivePeriod(new TimeOnly(17, 0), new TimeOnly(19, 0)), new Gathering(3, 5), new Completion(120, "Kej je vaš!"), new Location(45.2530, 19.8600), new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id));

        PublishedHungaryMonthChainGatheringOnTheChainBridge = new("Okupljanje kod Lančanog mosta", new ActivePeriod(new TimeOnly(10, 0), new TimeOnly(12, 0)), new Gathering(3, 10), new Completion(180, "Most je vaš!"), new Location(47.4990, 19.0430), new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.PublishedCurrentHungaryMonth.Id));
        PublishedHungaryMonthChainGatheringOnTheChainBridge.PublishWithChain();

        DraftSuboticaWeekChainGatheringWithoutLocation = new("Okupljanje na Paliću", new ActivePeriod(new TimeOnly(16, 0), new TimeOnly(18, 0)), new Gathering(3, 10), new Completion(100, "Palić je vaš!"), null, new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftSuboticaWeekWithUnpublishableChain.Id));

        PublishedActiveRaceChainGathering = new("Okupljanje kod Županije", new ActivePeriod(new TimeOnly(9, 0), new TimeOnly(18, 0)), new Gathering(3, 10), new Completion(0, "Ekipa je na okupu!"), new Location(45.7742, 19.1122), new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveTeamRace.Id));
        PublishedActiveRaceChainGathering.PublishWithChain();

        PublishedRetiredRaceChainGathering = new("Okupljanje kod Suvače", new ActivePeriod(new TimeOnly(9, 0), new TimeOnly(18, 0)), new Gathering(3, 10), new Completion(0, "Ekipa je na okupu!"), new Location(45.8297, 20.4653), new ChainMembership(ChainKind.Competition, CompetitionSeed.RetiredTeamRace.Id));
        PublishedRetiredRaceChainGathering.PublishWithChain();

        PublishedLobbyRaceChainGathering = new("Okupljanje kod Plave fontane", new ActivePeriod(new TimeOnly(9, 0), new TimeOnly(18, 0)), new Gathering(2, 10), new Completion(0, "Ekipa je na okupu!"), new Location(46.1005, 19.6651), new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveTeamRaceWithLobby.Id));
        PublishedLobbyRaceChainGathering.PublishWithChain();

        // Active the whole day, because the tests of a race solve it at the time they run.
        PublishedKulaRaceChainGathering = new("Okupljanje kod mlina", new ActivePeriod(new TimeOnly(0, 0), new TimeOnly(23, 59, 59)), new Gathering(2, 10), new Completion(0, "Ekipa je na okupu!"), new Location(45.6109, 19.5274), new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveKulaTeamRace.Id));
        PublishedKulaRaceChainGathering.PublishWithChain();
    }

    public static SocialChallenge[] All => [SunsetOnTheFortress, MidnightOnTheBridge, DawnOnTheBeachWithoutLocation, PublishedNoonOnTheSquare, RetiredMorningOnTheQuay, ArchivedPicnicInThePark, DraftNoviSadWeekChainGatheringOnTheQuay, DraftSuboticaWeekChainGatheringWithoutLocation, PublishedHungaryMonthChainGatheringOnTheChainBridge, DraftTeamRaceChainGatheringOfFour, DraftUnpublishableRaceChainGatheringAtTheTower, DraftUnpublishableRaceChainGatheringWithoutLocation, PublishedActiveRaceChainGathering, PublishedRetiredRaceChainGathering, PublishedLobbyRaceChainGathering, PublishedKulaRaceChainGathering];
}

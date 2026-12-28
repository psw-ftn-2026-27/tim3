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
        PublishedHungaryMonthChainGatheringOnTheChainBridge.PublishWithThematicChallenge();

        DraftSuboticaWeekChainGatheringWithoutLocation = new("Okupljanje na Paliću", new ActivePeriod(new TimeOnly(16, 0), new TimeOnly(18, 0)), new Gathering(3, 10), new Completion(100, "Palić je vaš!"), null, new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftSuboticaWeekWithUnpublishableChain.Id));
    }

    public static SocialChallenge[] All => [SunsetOnTheFortress, MidnightOnTheBridge, DawnOnTheBeachWithoutLocation, PublishedNoonOnTheSquare, RetiredMorningOnTheQuay, ArchivedPicnicInThePark, DraftNoviSadWeekChainGatheringOnTheQuay, DraftSuboticaWeekChainGatheringWithoutLocation, PublishedHungaryMonthChainGatheringOnTheChainBridge, DraftTeamRaceChainGatheringOfFour];
}

using Games.Domain.Competitions;
using Games.Domain.Locations;

namespace Games.Tests.Integration.Seeds;

internal static class CompetitionSeed
{
    public static readonly Competition DraftIndividualRaceWithChain = new(new CompetitionDetails("Trka kroz Sremske Karlovce", "Reši kviz i pronađi skrivena mesta pre ostalih.", 600),
        CompetitionType.Individual, new Location(45.2028, 19.9337), new ParticipantLimits(10, null), TimeSpan.FromMinutes(90));
    public static readonly Competition DraftTeamRaceWithChain = new(new CompetitionDetails("Timska trka na Fruškoj gori", "Timovi se okupljaju na planini.", 900),
        CompetitionType.Team, new Location(45.1580, 19.8620), new ParticipantLimits(4, 5), TimeSpan.FromMinutes(120));
    public static readonly Competition DraftIndividualRaceWithPublishableChain = new(new CompetitionDetails("Trka kroz Zrenjanin", "Reši kvizove i pronađi skrivene mostove.", 700),
        CompetitionType.Individual, new Location(45.3816, 20.3897), new ParticipantLimits(12, null), TimeSpan.FromMinutes(60));
    public static readonly Competition DraftTeamRaceWithUnpublishableChain = new(new CompetitionDetails("Timska trka kroz Vršac", "Timovi se okupljaju u podnožju kule.", 800),
        CompetitionType.Team, new Location(45.1206, 21.3036), new ParticipantLimits(5, 4), TimeSpan.FromMinutes(100));
    public static readonly Competition ActiveTeamRace;
    public static readonly Competition RetiredTeamRace;
    public static readonly Competition ActiveTeamRaceWithLobby;
    public static readonly Competition ActiveIndividualRaceWithStartableLobby;
    // Gathers where NinthExplorer stands, see UserPositionSeed.
    public static readonly Competition ActiveIndividualRaceWithEmptyLobby;
    // Their games are played, see RaceSeed.
    public static readonly Competition ActiveApatinRace;
    public static readonly Competition ActiveBecejRace;
    public static readonly Competition ActiveKulaTeamRace;

    // The published ones are published straight on the aggregate, because their chains (in SocialChallengeSeed
    // and LocationChallengeSeed)
    // can only be made once their ids exist; each still gets a published challenge, so the seeded state keeps P4.
    static CompetitionSeed()
    {
        ActiveTeamRace = new(new CompetitionDetails("Timska trka kroz Sombor", "Timovi obilaze centar grada.", 650),
            CompetitionType.Team, new Location(45.7742, 19.1122), new ParticipantLimits(6, 4), TimeSpan.FromMinutes(80));
        ActiveTeamRace.Publish();

        RetiredTeamRace = new(new CompetitionDetails("Timska trka kroz Kikindu", "Timovi obilaze gradski trg.", 550),
            CompetitionType.Team, new Location(45.8297, 20.4653), new ParticipantLimits(6, 4), TimeSpan.FromMinutes(70));
        RetiredTeamRace.Publish();
        RetiredTeamRace.Retire();

        ActiveTeamRaceWithLobby = new(new CompetitionDetails("Timska trka kroz Suboticu", "Timovi obilaze secesijske palate.", 750),
            CompetitionType.Team, new Location(46.1003, 19.6658), new ParticipantLimits(5, 3), TimeSpan.FromMinutes(75));
        ActiveTeamRaceWithLobby.Publish();

        ActiveIndividualRaceWithStartableLobby = new(new CompetitionDetails("Trka kroz Pančevo", "Pronađi skrivene svetionike.", 500),
            CompetitionType.Individual, new Location(44.8708, 20.6403), new ParticipantLimits(8, null), TimeSpan.FromMinutes(60));
        ActiveIndividualRaceWithStartableLobby.Publish();

        ActiveIndividualRaceWithEmptyLobby = new(new CompetitionDetails("Trka kroz Budimpeštu", "Pronađi skrivene kupole.", 850),
            CompetitionType.Individual, new Location(47.4979, 19.0402), new ParticipantLimits(8, null), TimeSpan.FromMinutes(90));
        ActiveIndividualRaceWithEmptyLobby.Publish();

        ActiveApatinRace = new(new CompetitionDetails("Apatinska trka", "Reši kviz i pronađi skrivene čamce.", 400),
            CompetitionType.Individual, new Location(45.6711, 18.9847), new ParticipantLimits(8, null), TimeSpan.FromMinutes(60));
        ActiveApatinRace.Publish();

        ActiveBecejRace = new(new CompetitionDetails("Bečejska trka", "Pronađi skrivene ustave.", 300),
            CompetitionType.Individual, new Location(45.6163, 20.0335), new ParticipantLimits(8, null), TimeSpan.FromMinutes(60));
        ActiveBecejRace.Publish();

        ActiveKulaTeamRace = new(new CompetitionDetails("Kulska timska trka", "Timovi se okupljaju kod mlina.", 900),
            CompetitionType.Team, new Location(45.6109, 19.5274), new ParticipantLimits(4, 3), TimeSpan.FromMinutes(60));
        ActiveKulaTeamRace.Publish();
    }

    public static Competition[] All => [DraftIndividualRaceWithChain, DraftTeamRaceWithChain, DraftIndividualRaceWithPublishableChain, DraftTeamRaceWithUnpublishableChain, ActiveTeamRace, RetiredTeamRace,
        ActiveTeamRaceWithLobby, ActiveIndividualRaceWithStartableLobby, ActiveIndividualRaceWithEmptyLobby,
        ActiveApatinRace, ActiveBecejRace, ActiveKulaTeamRace];
}

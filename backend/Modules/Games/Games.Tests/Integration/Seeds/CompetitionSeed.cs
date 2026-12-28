using Games.Domain.Competitions;
using Games.Domain.Locations;

namespace Games.Tests.Integration.Seeds;

internal static class CompetitionSeed
{
    public static readonly Competition DraftIndividualRaceWithChain = new(new CompetitionDetails("Trka kroz Sremske Karlovce", "Reši kviz i pronađi skrivena mesta pre ostalih.", 600),
        CompetitionType.Individual, new Location(45.2028, 19.9337), new ParticipantLimits(10, null), TimeSpan.FromMinutes(90));
    public static readonly Competition DraftTeamRaceWithChain = new(new CompetitionDetails("Timska trka na Fruškoj gori", "Timovi se okupljaju na planini.", 900),
        CompetitionType.Team, new Location(45.1580, 19.8620), new ParticipantLimits(4, 5), TimeSpan.FromMinutes(120));

    public static Competition[] All => [DraftIndividualRaceWithChain, DraftTeamRaceWithChain];
}

using Games.Domain.Competitions;
using Games.Domain.Locations;

namespace Games.Tests.Integration.Seeds;

internal static class CompetitionSeed
{
    public static readonly Competition DraftIndividualRaceWithChain = new("Trka kroz Sremske Karlovce", "Reši kviz i pronađi skrivena mesta pre ostalih.",
        CompetitionType.Individual, 600, new Location(45.2028, 19.9337), 10, null, TimeSpan.FromMinutes(90));
    public static readonly Competition DraftTeamRaceWithChain = new("Timska trka na Fruškoj gori", "Timovi se okupljaju na planini.",
        CompetitionType.Team, 900, new Location(45.1580, 19.8620), 4, 5, TimeSpan.FromMinutes(120));

    public static Competition[] All => [DraftIndividualRaceWithChain, DraftTeamRaceWithChain];
}

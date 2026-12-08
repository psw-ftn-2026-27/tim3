using Games.Domain.ThematicChallenges;

namespace Games.Tests.Integration.Seeds;

internal static class ThematicChallengeSeed
{
    public static readonly ThematicChallenge DraftNoviSadWeekWithChain = new("Nedelja u Novom Sadu", "Upoznaj Novi Sad kroz kviz, druženje i potragu.",
        new Place(PlaceKind.City, "Novi Sad"), 500, "/api/media/images/novi-sad.jpg");
    public static readonly ThematicChallenge DraftSerbiaMonthWithoutChain = new("Mesec Srbije", null,
        new Place(PlaceKind.Country, "Srbija"), 2000, null);

    public static ThematicChallenge[] All => [DraftNoviSadWeekWithChain, DraftSerbiaMonthWithoutChain];
}

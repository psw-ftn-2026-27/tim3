using Games.Domain.ThematicChallenges;

namespace Games.Tests.Integration.Seeds;

internal static class ThematicChallengeSeed
{
    public static readonly ThematicChallenge DraftNoviSadWeekWithChain = new("Nedelja u Novom Sadu", "Upoznaj Novi Sad kroz kviz, druženje i potragu.",
        new Place(PlaceKind.City, "Novi Sad"), 500, "/api/media/images/novi-sad.jpg");
    public static readonly ThematicChallenge DraftSerbiaMonthWithoutChain = new("Mesec Srbije", null,
        new Place(PlaceKind.Country, "Srbija"), 2000, null);
    public static readonly ThematicChallenge DraftSuboticaWeekWithUnpublishableChain = new("Nedelja u Subotici", "Upoznaj Suboticu kroz kviz i druženje.",
        new Place(PlaceKind.City, "Subotica"), 400, null);
    public static readonly ThematicChallenge DraftCroatiaMonthWithChain = new("Mesec Hrvatske", null,
        new Place(PlaceKind.Country, "Hrvatska"), 1800, null);
    public static readonly ThematicChallenge PublishedCurrentHungaryMonth;
    public static readonly ThematicChallenge PublishedExpiredBelgradeWeek;

    // The published ones are published straight on the aggregate, because their chains (in LocationChallengeSeed)
    // can only be made once their ids exist; each still gets two chained challenges, so the seeded state keeps P2.
    static ThematicChallengeSeed()
    {
        PublishedCurrentHungaryMonth = new("Mesec Mađarske", null, new Place(PlaceKind.Country, "Mađarska"), 1500, "/api/media/images/madjarska.jpg");
        PublishedCurrentHungaryMonth.Publish(DateTime.UtcNow.AddDays(-3));

        PublishedExpiredBelgradeWeek = new("Nedelja u Beogradu", null, new Place(PlaceKind.City, "Beograd"), 500, "/api/media/images/beograd.jpg");
        PublishedExpiredBelgradeWeek.Publish(DateTime.UtcNow.AddDays(-10));
    }

    public static ThematicChallenge[] All => [DraftNoviSadWeekWithChain, DraftSerbiaMonthWithoutChain, DraftSuboticaWeekWithUnpublishableChain, DraftCroatiaMonthWithChain, PublishedCurrentHungaryMonth, PublishedExpiredBelgradeWeek];
}

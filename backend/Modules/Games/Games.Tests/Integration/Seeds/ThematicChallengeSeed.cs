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
    public static readonly ThematicChallenge PublishedCurrentHungaryMonth;
    public static readonly ThematicChallenge PublishedExpiredBelgradeWeek;

    static ThematicChallengeSeed()
    {
        PublishedCurrentHungaryMonth = new("Mesec Mađarske", null, new Place(PlaceKind.Country, "Mađarska"), 1500, "/api/media/images/madjarska.jpg");
        PublishedCurrentHungaryMonth.Publish(DateTime.UtcNow.AddDays(-3));

        PublishedExpiredBelgradeWeek = new("Nedelja u Beogradu", null, new Place(PlaceKind.City, "Beograd"), 500, "/api/media/images/beograd.jpg");
        PublishedExpiredBelgradeWeek.Publish(DateTime.UtcNow.AddDays(-10));
    }

    public static ThematicChallenge[] All => [DraftNoviSadWeekWithChain, DraftSerbiaMonthWithoutChain, DraftSuboticaWeekWithUnpublishableChain, PublishedCurrentHungaryMonth, PublishedExpiredBelgradeWeek];
}

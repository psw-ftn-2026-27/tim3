using Exploration.Domain.AudioGuides;

namespace Exploration.Tests.Integration.Seeds;

internal static class AudioGuideSeed
{
    public static readonly AudioGuide MonasteriesWithEveryKeyPointRecorded;
    public static readonly AudioGuide OldTownWithFirstAndLastKeyPointRecorded;
    public static readonly AudioGuide PublishedOnTheStrand;

    static AudioGuideSeed()
    {
        MonasteriesWithEveryKeyPointRecorded = new(TourSeed.PublishedMonasteries.Id);
        MonasteriesWithEveryKeyPointRecorded.Record(TourSeed.PublishedMonasteries.KeyPoints[0].Id, "https://example.com/audio/krusedol.mp3", "Dobro došli u manastir Krušedol, zadužbinu porodice Branković.");
        MonasteriesWithEveryKeyPointRecorded.Record(TourSeed.PublishedMonasteries.KeyPoints[1].Id, "https://example.com/audio/grgeteg.mp3", "Pred vama je manastir Grgeteg na južnim padinama Fruške gore.");

        OldTownWithFirstAndLastKeyPointRecorded = new(TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id);
        OldTownWithFirstAndLastKeyPointRecorded.Record(TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.KeyPoints[0].Id, "https://example.com/audio/trg-slobode.mp3", "Stojimo ispred Gradske kuće na Trgu slobode.");
        OldTownWithFirstAndLastKeyPointRecorded.Record(TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.KeyPoints[2].Id, "https://example.com/audio/dunavski-park.mp3", "Tura se završava kod jezerceta u Dunavskom parku.");

        PublishedOnTheStrand = new(TourSeed.PublishedFreeStrand.Id);
        PublishedOnTheStrand.Record(TourSeed.PublishedFreeStrand.KeyPoints[0].Id, "https://example.com/audio/most-slobode.mp3", "Polazimo ispod Mosta slobode.");
        PublishedOnTheStrand.Record(TourSeed.PublishedFreeStrand.KeyPoints[1].Id, "https://example.com/audio/strand.mp3", "Stigli smo na gradsku plažu Štrand.");
        new AudioGuidePolicy().Publish(TourSeed.PublishedFreeStrand, PublishedOnTheStrand);
    }

    public static AudioGuide[] All => [MonasteriesWithEveryKeyPointRecorded, OldTownWithFirstAndLastKeyPointRecorded, PublishedOnTheStrand];
}

using Shared.Tests;
using Social.Domain.Blogs;

namespace Social.Tests.Integration.Seeds;

internal static class BlogSeed
{
    public static readonly Blog FortressImpressions = new(WellKnownUsers.Explorer, "Utisci sa tvrđave", "Obilazak Petrovaradinske tvrđave ostavio je snažan utisak: podzemne galerije, Sahat kula i pogled na Dunav.", ["https://example.com/tvrdjava.jpg"]);
    public static readonly Blog CityNotes = new(WellKnownUsers.Explorer, "Beleške iz grada", "Kratke beleške sa šetnje centrom grada.", []);
    public static readonly Blog SecondExplorersDiary = new(WellKnownUsers.SecondExplorer, "Tuđi dnevnik", "Beleške drugog autora, vidljive samo njemu.", []);
    public static readonly Blog PublishedRiverbank;
    public static readonly Blog CommentedMuseumVisit;
    public static readonly Blog CommentedByExplorer;
    public static readonly Blog ArchivedFestival;
    public static readonly Blog VotedCoastline;
    public static readonly Blog HighlyRatedViewpoint;
    public static readonly Blog UnratedTrail;
    public static readonly Blog PoorlyRatedDetour;
    public static readonly Blog FruskaGoraStory;
    public static readonly Blog SecondFruskaGoraStory;
    public static readonly Blog ThirdFruskaGoraStory;
    public static readonly Blog DunavStory;
    public static readonly Blog StoryOnUnavailableTour;

    static BlogSeed()
    {
        PublishedRiverbank = new(WellKnownUsers.Explorer, "Zalasci na keju", "Fotografije i utisci sa večernje šetnje novosadskim kejom.", []);
        PublishedRiverbank.Publish();

        CommentedMuseumVisit = new(WellKnownUsers.Explorer, "Poseta muzeju", "Utisci sa stalne postavke Muzeja Vojvodine.", []);
        CommentedMuseumVisit.Publish();
        CommentedMuseumVisit.AddComment(WellKnownUsers.Administrator, "Odlična preporuka!");

        CommentedByExplorer = new(WellKnownUsers.SecondExplorer, "Šetnja parkom", "Utisci sa šetnje gradskim parkom.", []);
        CommentedByExplorer.Publish();
        CommentedByExplorer.AddComment(WellKnownUsers.Explorer, "Divno mesto za predah.");

        ArchivedFestival = new(WellKnownUsers.Explorer, "Dani festivala", "Zaokružen izveštaj sa gradskog festivala, sadržaj je završen.", []);
        ArchivedFestival.Publish();
        ArchivedFestival.Archive();

        VotedCoastline = new(WellKnownUsers.Explorer, "Obala u sumrak", "Utisci sa šetnje obalom u sumrak.", []);
        VotedCoastline.Publish();
        VotedCoastline.CastVote(WellKnownUsers.SecondExplorer, VoteType.Up);

        HighlyRatedViewpoint = new(WellKnownUsers.Explorer, "Vidikovac na brdu", "Panorama grada sa najvišeg vidikovca.", []);
        HighlyRatedViewpoint.Publish();
        HighlyRatedViewpoint.CastVote(WellKnownUsers.Administrator, VoteType.Up);
        HighlyRatedViewpoint.CastVote(WellKnownUsers.SecondExplorer, VoteType.Up);
        HighlyRatedViewpoint.CastVote(WellKnownUsers.ThirdExplorer, VoteType.Down);

        UnratedTrail = new(WellKnownUsers.Explorer, "Staza bez ocene", "Opis šetnje stazom koju još niko nije ocenio.", []);
        UnratedTrail.Publish();

        PoorlyRatedDetour = new(WellKnownUsers.Explorer, "Zaobilaznica", "Utisci sa zaobilaznog puta koji nije ispunio očekivanja.", []);
        PoorlyRatedDetour.Publish();
        PoorlyRatedDetour.CastVote(WellKnownUsers.Administrator, VoteType.Up);
        PoorlyRatedDetour.CastVote(WellKnownUsers.SecondExplorer, VoteType.Down);
        PoorlyRatedDetour.CastVote(WellKnownUsers.ThirdExplorer, VoteType.Down);

        FruskaGoraStory = new(WellKnownUsers.Explorer, "Priča sa Fruške gore", "Utisci sa obilaska fruškogorskih manastira.", [], TourStubSeed.PublishedFruskaGora.Id);
        FruskaGoraStory.Publish();

        SecondFruskaGoraStory = new(WellKnownUsers.SecondExplorer, "Još jedna priča sa Fruške gore", "Drugi autor o istom obilasku.", [], TourStubSeed.PublishedFruskaGora.Id);
        SecondFruskaGoraStory.Publish();

        ThirdFruskaGoraStory = new(WellKnownUsers.ThirdExplorer, "Treća priča sa Fruške gore", "Treći autor o istom obilasku.", [], TourStubSeed.PublishedFruskaGora.Id);
        ThirdFruskaGoraStory.Publish();

        DunavStory = new(WellKnownUsers.Explorer, "Priča sa Dunava", "Utisci sa dunavske ture.", [], TourStubSeed.PublishedDunav.Id);
        DunavStory.Publish();

        // Linked while its tour was published; the tour is unpublished now, so editing the blog
        // without changing the tour must still work.
        StoryOnUnavailableTour = new(WellKnownUsers.Explorer, "Priča sa povučene ture", "Blog vezan za turu koja je kasnije povučena iz objave.", [], TourStubSeed.UnpublishedDraft.Id);
        StoryOnUnavailableTour.Publish();
    }

    public static Blog[] All => [FortressImpressions, CityNotes, SecondExplorersDiary, PublishedRiverbank, CommentedMuseumVisit, CommentedByExplorer, ArchivedFestival, VotedCoastline, HighlyRatedViewpoint, UnratedTrail, PoorlyRatedDetour, FruskaGoraStory, SecondFruskaGoraStory, ThirdFruskaGoraStory, DunavStory, StoryOnUnavailableTour];
}

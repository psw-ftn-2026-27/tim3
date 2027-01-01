using Games.Domain.Chains;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class QuizSeed
{
    public static readonly Guid OtherAdministrator = Guid.Parse("00000000-0000-0000-0000-0000000000a2");

    public static readonly Quiz EmptyMuseumQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Muzej Vojvodine", "", 10));
    public static readonly Quiz FortressQuiz;
    public static readonly Quiz OtherAdministratorsQuiz;
    public static readonly Quiz ReadyToPublishCathedralQuiz;
    public static readonly Quiz PublishedSynagogueQuiz;
    public static readonly Quiz PublishedDanubeParkQuiz;
    public static readonly Quiz RetiredBridgeQuiz;
    public static readonly Quiz ArchivedMarketQuiz;
    public static readonly Quiz DraftNoviSadWeekChainQuiz;
    public static readonly Quiz DraftSuboticaWeekChainQuiz;
    public static readonly Quiz PublishedHungaryMonthChainDanubeQuiz;
    public static readonly Quiz DraftPublishableRaceChainTownHallQuiz;
    public static readonly Quiz DraftPublishableRaceChainTheatreQuiz;
    public static readonly Quiz DraftIndividualRaceChainQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Karlovačka gimnazija", "Odgovori na pitanja o gimnaziji.", 0), new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftIndividualRaceWithChain.Id));
    public static readonly Quiz PublishedConquestGalleryQuizInOldTown;
    public static readonly Quiz DraftConquestLighthouseQuizOutsideNeighbourhoods;

    public static readonly Quiz PublishedApatinRaceChainQuiz;

    static QuizSeed()
    {
        FortressQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o istoriji tvrđave.", 50));
        FortressQuiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false), new Answer("Tisa", false)]);

        OtherAdministratorsQuiz = new(OtherAdministrator, new QuizDetails("Trg slobode", "Kviz drugog administratora.", 20));
        OtherAdministratorsQuiz.AddQuestion("Koji je trg glavni?", [new Answer("Trg slobode", true), new Answer("Trg mladenaca", false)]);

        ReadyToPublishCathedralQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Katedrala", "Odgovori na tri pitanja o katedrali.", 30));
        ReadyToPublishCathedralQuiz.AddQuestion("Na kom trgu je katedrala?", [new Answer("Trg slobode", true), new Answer("Trg galerija", false)]);
        ReadyToPublishCathedralQuiz.AddQuestion("Kom svecu je posvećena?", [new Answer("Svetoj Mariji", true), new Answer("Svetom Đorđu", false)]);
        ReadyToPublishCathedralQuiz.AddQuestion("U kom stilu je građena?", [new Answer("Neogotičkom", true), new Answer("Baroknom", false), new Answer("Romanskom", false)]);
        ReadyToPublishCathedralQuiz.UpdateDetails(new QuizDetails("Katedrala", "Odgovori na tri pitanja o katedrali.", 30), new Location(45.2553, 19.8451));

        PublishedSynagogueQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Sinagoga", "Odgovori na tri pitanja o sinagogi.", 40));
        PublishedSynagogueQuiz.AddQuestion("U kojoj ulici je sinagoga?", [new Answer("Jevrejskoj", true), new Answer("Zmaj Jovinoj", false)]);
        PublishedSynagogueQuiz.AddQuestion("Ko je projektovao sinagogu?", [new Answer("Lipot Baumhorn", true), new Answer("Ödön Lechner", false)]);
        PublishedSynagogueQuiz.AddQuestion("Za šta se sinagoga danas koristi?", [new Answer("Koncerte", true), new Answer("Sport", false)]);
        PublishedSynagogueQuiz.UpdateDetails(new QuizDetails("Sinagoga", "Odgovori na tri pitanja o sinagogi.", 40), new Location(45.2556, 19.8406));
        PublishedSynagogueQuiz.Publish();

        PublishedDanubeParkQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Dunavski park", "Odgovori na tri pitanja o parku.", 60));
        PublishedDanubeParkQuiz.AddQuestion("Uz koju reku je park?", [new Answer("Dunav", true), new Answer("Tisa", false)]);
        PublishedDanubeParkQuiz.AddQuestion("Koja ptica živi na jezercetu?", [new Answer("Labud", true), new Answer("Roda", false)]);
        PublishedDanubeParkQuiz.AddQuestion("Čija bista stoji u parku?", [new Answer("Đure Jakšića", true), new Answer("Branka Radičevića", false)]);
        PublishedDanubeParkQuiz.UpdateDetails(new QuizDetails("Dunavski park", "Odgovori na tri pitanja o parku.", 60), new Location(45.2548, 19.8512));
        PublishedDanubeParkQuiz.Publish();

        RetiredBridgeQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Mostovi", "Odgovori na tri pitanja o mostovima.", 25));
        RetiredBridgeQuiz.AddQuestion("Koliko mostova ima Novi Sad?", [new Answer("Tri", true), new Answer("Sedam", false)]);
        RetiredBridgeQuiz.AddQuestion("Koji most je najstariji?", [new Answer("Varadinski", true), new Answer("Most slobode", false)]);
        RetiredBridgeQuiz.AddQuestion("Preko koje reke vode?", [new Answer("Dunav", true), new Answer("Tisa", false)]);
        RetiredBridgeQuiz.UpdateDetails(new QuizDetails("Mostovi", "Odgovori na tri pitanja o mostovima.", 25), new Location(45.2522, 19.8622));
        RetiredBridgeQuiz.Publish();
        RetiredBridgeQuiz.Retire();

        ArchivedMarketQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Ribarska pijaca", "Odgovori na tri pitanja o pijaci.", 15));
        ArchivedMarketQuiz.AddQuestion("Uz koju reku je pijaca?", [new Answer("Dunav", true), new Answer("Tisa", false)]);
        ArchivedMarketQuiz.AddQuestion("Šta se najviše prodaje?", [new Answer("Riba", true), new Answer("Cveće", false)]);
        ArchivedMarketQuiz.AddQuestion("Kojim danima radi?", [new Answer("Svakim danom", true), new Answer("Samo nedeljom", false)]);
        ArchivedMarketQuiz.UpdateDetails(new QuizDetails("Ribarska pijaca", "Odgovori na tri pitanja o pijaci.", 15), new Location(45.2581, 19.8519));
        ArchivedMarketQuiz.Publish();
        ArchivedMarketQuiz.Retire();
        ArchivedMarketQuiz.Archive();

        DraftNoviSadWeekChainQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Zmaj Jovina ulica", "Odgovori na tri pitanja o ulici.", 35), new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id));
        DraftNoviSadWeekChainQuiz.AddQuestion("Kome je ulica posvećena?", [new Answer("Jovanu Jovanoviću Zmaju", true), new Answer("Đuri Jakšiću", false)]);
        DraftNoviSadWeekChainQuiz.AddQuestion("Gde se ulica završava?", [new Answer("Na Trgu slobode", true), new Answer("Na keju", false)]);
        DraftNoviSadWeekChainQuiz.AddQuestion("Čiji spomenik stoji u ulici?", [new Answer("Zmaja", true), new Answer("Miletića", false)]);
        DraftNoviSadWeekChainQuiz.UpdateDetails(new QuizDetails("Zmaj Jovina ulica", "Odgovori na tri pitanja o ulici.", 35), new Location(45.2560, 19.8455));

        DraftSuboticaWeekChainQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Gradska kuća", "Odgovori na tri pitanja o Gradskoj kući.", 30), new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.DraftSuboticaWeekWithUnpublishableChain.Id));
        DraftSuboticaWeekChainQuiz.AddQuestion("U kom stilu je građena?", [new Answer("Secesiji", true), new Answer("Baroku", false)]);
        DraftSuboticaWeekChainQuiz.AddQuestion("Koliko je visoka kula?", [new Answer("76 m", true), new Answer("30 m", false)]);
        DraftSuboticaWeekChainQuiz.AddQuestion("Kada je završena?", [new Answer("1912. godine", true), new Answer("1850. godine", false)]);
        DraftSuboticaWeekChainQuiz.UpdateDetails(new QuizDetails("Gradska kuća", "Odgovori na tri pitanja o Gradskoj kući.", 30), new Location(46.1003, 19.6656));

        PublishedHungaryMonthChainDanubeQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Dunav u Budimpešti", "Odgovori na tri pitanja o Dunavu.", 45), new ChainMembership(ChainKind.ThematicChallenge, ThematicChallengeSeed.PublishedCurrentHungaryMonth.Id));
        PublishedHungaryMonthChainDanubeQuiz.AddQuestion("Koliko mostova ima Budimpešta?", [new Answer("Devet", true), new Answer("Tri", false)]);
        PublishedHungaryMonthChainDanubeQuiz.AddQuestion("Koji most je najstariji?", [new Answer("Lančani", true), new Answer("Elizabetin", false)]);
        PublishedHungaryMonthChainDanubeQuiz.AddQuestion("Koje ostrvo je između Budima i Pešte?", [new Answer("Margitino", true), new Answer("Čepel", false)]);
        PublishedHungaryMonthChainDanubeQuiz.UpdateDetails(new QuizDetails("Dunav u Budimpešti", "Odgovori na tri pitanja o Dunavu.", 45), new Location(47.4980, 19.0403));
        PublishedHungaryMonthChainDanubeQuiz.PublishWithChain();

        DraftPublishableRaceChainTownHallQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Gradska kuća u Zrenjaninu", "Odgovori na tri pitanja o Gradskoj kući.", 0), new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftIndividualRaceWithPublishableChain.Id));
        DraftPublishableRaceChainTownHallQuiz.AddQuestion("Na kom trgu je Gradska kuća?", [new Answer("Trgu slobode", true), new Answer("Trgu galerija", false)]);
        DraftPublishableRaceChainTownHallQuiz.AddQuestion("Na kojoj reci je grad?", [new Answer("Begeju", true), new Answer("Dunavu", false)]);
        DraftPublishableRaceChainTownHallQuiz.AddQuestion("Šta se nalazi iza zgrade?", [new Answer("Park", true), new Answer("Pijaca", false)]);
        DraftPublishableRaceChainTownHallQuiz.UpdateDetails(new QuizDetails("Gradska kuća u Zrenjaninu", "Odgovori na tri pitanja o Gradskoj kući.", 0), new Location(45.3816, 20.3897));

        DraftPublishableRaceChainTheatreQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Pozorište u Zrenjaninu", "Odgovori na tri pitanja o pozorištu.", 0), new ChainMembership(ChainKind.Competition, CompetitionSeed.DraftIndividualRaceWithPublishableChain.Id));
        DraftPublishableRaceChainTheatreQuiz.AddQuestion("Kako se zove pozorište?", [new Answer("Toša Jovanović", true), new Answer("Sterija", false)]);
        DraftPublishableRaceChainTheatreQuiz.AddQuestion("Na kom trgu je pozorište?", [new Answer("Trgu slobode", true), new Answer("Trgu galerija", false)]);
        DraftPublishableRaceChainTheatreQuiz.AddQuestion("Šta se u njemu izvodi?", [new Answer("Predstave", true), new Answer("Utakmice", false)]);
        DraftPublishableRaceChainTheatreQuiz.UpdateDetails(new QuizDetails("Pozorište u Zrenjaninu", "Odgovori na tri pitanja o pozorištu.", 0), new Location(45.3809, 20.3889));

        PublishedApatinRaceChainQuiz = new(WellKnownUsers.Administrator, new QuizDetails("Apatinska marina", "Odgovori na tri pitanja o marini.", 0), new ChainMembership(ChainKind.Competition, CompetitionSeed.ActiveApatinRace.Id));
        PublishedApatinRaceChainQuiz.AddQuestion("Na kojoj reci je marina?", [new Answer("Dunavu", true), new Answer("Tisi", false)]);
        PublishedApatinRaceChainQuiz.AddQuestion("Koja zemlja je preko reke?", [new Answer("Hrvatska", true), new Answer("Rumunija", false)]);
        PublishedApatinRaceChainQuiz.AddQuestion("Po čemu je grad poznat?", [new Answer("Po pivu", true), new Answer("Po vinu", false)]);
        PublishedApatinRaceChainQuiz.UpdateDetails(new QuizDetails("Apatinska marina", "Odgovori na tri pitanja o marini.", 0), new Location(45.6711, 18.9847));
        PublishedApatinRaceChainQuiz.PublishWithChain();

        PublishedConquestGalleryQuizInOldTown = new(WellKnownUsers.Administrator, new QuizDetails("Galerija Matice srpske", "Odgovori na tri pitanja o galeriji.", 35));
        PublishedConquestGalleryQuizInOldTown.AddQuestion("Na kom trgu je galerija?", [new Answer("Trgu galerija", true), new Answer("Trgu slobode", false)]);
        PublishedConquestGalleryQuizInOldTown.AddQuestion("U kom gradu je osnovana?", [new Answer("Pešti", true), new Answer("Beču", false)]);
        PublishedConquestGalleryQuizInOldTown.AddQuestion("Šta galerija izlaže?", [new Answer("Slike", true), new Answer("Automobile", false)]);
        PublishedConquestGalleryQuizInOldTown.UpdateDetails(new QuizDetails("Galerija Matice srpske", "Odgovori na tri pitanja o galeriji.", 35), new Location(45.2540, 19.8427));
        PublishedConquestGalleryQuizInOldTown.Publish();
        PublishedConquestGalleryQuizInOldTown.UseForConquest();

        DraftConquestLighthouseQuizOutsideNeighbourhoods = new(WellKnownUsers.Administrator, new QuizDetails("Svetionik na ušću Tise", "", 20));
        DraftConquestLighthouseQuizOutsideNeighbourhoods.UpdateDetails(new QuizDetails("Svetionik na ušću Tise", "", 20), new Location(45.1406, 20.2797));
        DraftConquestLighthouseQuizOutsideNeighbourhoods.UseForConquest();
    }

    public static Quiz[] All => [EmptyMuseumQuiz, FortressQuiz, OtherAdministratorsQuiz, ReadyToPublishCathedralQuiz, PublishedSynagogueQuiz, PublishedDanubeParkQuiz, RetiredBridgeQuiz, ArchivedMarketQuiz, DraftNoviSadWeekChainQuiz, DraftSuboticaWeekChainQuiz, PublishedHungaryMonthChainDanubeQuiz, DraftIndividualRaceChainQuiz, DraftPublishableRaceChainTownHallQuiz, DraftPublishableRaceChainTheatreQuiz, PublishedApatinRaceChainQuiz, PublishedConquestGalleryQuizInOldTown, DraftConquestLighthouseQuizOutsideNeighbourhoods];
}

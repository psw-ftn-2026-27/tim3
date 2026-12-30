# Modul Recommendations

Modul Recommendations je platformski modul zadužen za preporuke na osnovu veza između korisnika i tura. Sastoji se od tri projekta. Projekat `Recommendations` sadrži sam modul, projekat `Recommendations.Contracts` kontrakt `IRecommendationsApi` preko kog drugi moduli traže preporuke, a projekat `Recommendations.Tests` njegove testove. Studenti ovaj modul koriste kroz kontrakt, ali ga ne menjaju i iz svojih modula referenciraju samo `Recommendations.Contracts`.

## Problem koji rešava

Turista treba da nađe ljude sličnih interesovanja i kada im ne zna ime. Takve ljude otkrivaju veze: koga prate ljudi koje on prati i ko je sa njim u klubu. Traženje „veze preko veze“ kroz tabele traži više spajanja, a u grafovskoj bazi je to jedan kratak upit.

Turista koji je završio turu treba da nađe sledeću. Nju otkrivaju ture koje su drugi korisnici završili posle iste ture i ture koje se najviše kupuju.

Praćenja i članstva pripadaju modulu Social, završene ture modulu Exploration, a kupovine modulu Payment. Modul Recommendations drži samo njihovu kopiju u grafu i iz nje računa kandidate, a šta od toga sme da se prikaže odlučuje modul koji pita.

## Pravila

- Kandidat je osoba koju prati neko koga korisnik prati ili član kluba u kom je i korisnik. Korisnik nikada nije kandidat samom sebi, a ni osoba koju već prati.
- Kandidati su poređani po ukupnom broju zajedničkih veza, od najvećeg. Jedno zajedničko praćenje i jedan zajednički klub vrede isto, a kod istog broja veza redosled određuje identifikator.
- Vraća se najviše 50 kandidata, jer modul koji pita neke od njih uklanja po svojim pravilima.
- Broj zajedničkih praćenja se ne otkriva kada je veza samo jedna ili kada osobu prate svi koje korisnik prati. Tada kontrakt kaže samo da zajednička praćenja postoje.
- Povezanost sa korisnikom je najkraći put preko praćenja, od korisnika ka drugoj osobi, sa najviše 3 osobe između njih. Klubovi i praćenja u suprotnom smeru se ne računaju, a direktno praćenje se zanemaruje, jer o njemu odlučuje Social na osnovu trenutnih podataka.
- Kada je između njih jedna osoba, drugu osobu prate ljudi koje korisnik prati, pa za broj važi pravilo o zajedničkim praćenjima. Za put preko 2 ili 3 osobe kontrakt kaže samo da dalja veza postoji. Preko koga put ide ne vraća se nikada.
- Sledeća tura je prva tura koju je isti korisnik završio posle date, bez obzira na to koliko je vremena prošlo. Tura koju je korisnik završio više puta računa se samo prvi put, pa se korisnik u jednom prelazu broji jednom i tura nikada ne sledi samu sebe.
- Prelaz sa ture na turu vraća se samo ako ga je napravilo najmanje 3 korisnika. Isto važi za svaki prelaz u nizu od tri ture, a ture u nizu su međusobno različite.
- Najpopularnija je tura sa najviše kupaca. Broj kupaca ne napušta modul. Ture koje je korisnik već kupio, završio ili odbacio ne ulaze među najpopularnije, jer bi zauzele mesto drugima.
- Lista tura i lista nizova imaju najviše po 50 članova, od najčešćih.
- Odbačena tura ostaje zapamćena i posle nove izgradnje grafa.
- Odbačena osoba se tom korisniku više ne preporučuje, ni posle ponovne izgradnje grafa. Korisnik ne može da odbaci samog sebe.
- Korisnik može da isključi upotrebu svojih podataka za tuđe preporuke. Isključen korisnik nije kandidat nikome i nijedna povezanost ne vodi do njega ni preko njega, a njegova praćenja, završene ture i kupovine se ne broje u tuđim preporukama. Broj zajedničkih praćenja i broj ljudi koje korisnik prati računaju se bez isključenih, a prelaz mora da napravi najmanje 3 korisnika koji nisu isključeni. Isključen korisnik i dalje dobija svoje preporuke.
- Isključivanje važi odmah i ostaje zapamćeno i posle nove izgradnje grafa. Korisnik koji ništa nije birao nije isključen.

## Kontrakt

`Recommendations.Contracts` sadrži interfejs `IRecommendationsApi` sa deset metoda:

- `GetUserCandidatesAsync(Guid userId)` vraća `UserCandidateLookup` sa statusom `Available` i kandidatima (možda nijednim), ili `Unavailable` kada graf nije podešen ili ne odgovara. Nedostupan graf je odgovor, a ne izuzetak. `UserCandidate` nosi identifikator osobe, da li ima zajedničkih praćenja, njihov broj koji sme da se prikaže ili `null`, i identifikatore zajedničkih klubova.
- `GetUserConnectionAsync(Guid userId, Guid otherUserId)` vraća `UserConnectionLookup` sa statusom `SharedFollows` (drugu osobu prate ljudi koje korisnik prati, uz broj koji sme da se prikaže ili `null`), `Distant` (postoji dalja veza), `None` (veze nema) ili `Unavailable`. Odbačene osobe ne utiču na odgovor.
- `DismissUserAsync(Guid userId, Guid dismissedUserId)` pamti odbačenu osobu. Ponovno odbacivanje ne menja ništa, a odbacivanje samog sebe baca `DomainException`.
- `GetTourCandidatesAsync(Guid userId, Guid completedTourId)` vraća `TourCandidateLookup` sa statusom `Available`, čestim sledećim turama i brojem korisnika za svaku, najpopularnijim turama i svim turama koje je korisnik odbacio, ili `Unavailable`. Odbačene ture se vraćaju zato što modul koji pita ima i svoje kandidate.
- `GetTourPathsAsync(Guid tourId)` vraća `TourPathLookup` sa čestim nastavcima date ture od još dve ture, ili `Unavailable`. Niz je čest koliko i njegov ređi prelaz.
- `DismissTourAsync(Guid userId, Guid tourId)` pamti odbačenu turu. Ponovno odbacivanje ne menja ništa.
- `GetSettingsAsync(Guid userId)` vraća `UserRecommendationSettings` sa podatkom da li je korisnik isključen (`HasOptedOut`).
- `OptOutAsync(Guid userId)` isključuje upotrebu korisnikovih podataka za tuđe preporuke, a `OptInAsync(Guid userId)` je ponovo uključuje. Ponovljen poziv ne menja ništa.
- `RequestRefresh()` javlja da su se praćenja ili članstva promenila i odmah se vraća. Ne nosi podatke, a izgubljen poziv ne pravi štetu. Poziva se posle uspešnog `SaveChangesAsync`. Ovo je jedini izuzetak od pravila da modul koji poseduje uzrok ne obaveštava druge (vidi odeljak Events u `backend/AGENTS.md`).

Podaci iz grafa smeju da kasne do sledeće izgradnje. Zato modul koji pita u trenutku prikaza sam proverava sve što tada mora da važi: da li korisnik osobu već prati, da li su oboje i dalje u klubu i da li osoba još postoji, a za turu da li je objavljena i da li ju je korisnik u međuvremenu kupio ili završio.

## Graf

Graf je u bazi Neo4j. Čvorovi su `User`, `Club` i `Tour`, samo sa svojstvom `id`, a veze `FOLLOWS` (korisnik prati korisnika), `MEMBER_OF` (korisnik je član kluba), `COMPLETED` (korisnik je završio turu) i `BOUGHT` (korisnik je kupio turu). Veza `COMPLETED` nosi i vreme prvog završetka `completedAt`, jer ono određuje redosled tura. Imena, nazivi i svi drugi podaci ostaju u PostgreSQL-u.

Graf nikada nije izvor istine: sme da se obriše u bilo kom trenutku, a sledeća izgradnja ga vraća. Odbačene osobe i ture i izbor korisnika da se isključi ne mogu se izračunati iz drugih podataka, pa se čuvaju u PostgreSQL-u, u šemi `recommendations`.

Isključen korisnik ostaje u grafu sa svim svojim vezama, jer iz njih dobija svoje preporuke. Spisak isključenih se čita iz PostgreSQL-a pri svakom pitanju i predaje upitu nad grafom, pa izbor važi bez nove izgradnje.

`GraphBuildingService.RebuildAsync` uzima sva praćenja i članstva kroz `ISocialApi`, završene ture kroz `IExplorationApi` i kupovine kroz `IPaymentApi` i menja ceo graf u jednoj transakciji, pa niko ne vidi napola izgrađene veze. Poziva ga posao u pozadini `GraphRefreshJob`:

- pri pokretanju aplikacije,
- nekoliko sekundi posle poziva `RequestRefresh` (više poziva u tom vremenu daje jednu izgradnju),
- najkasnije na svakih sat vremena.

Neuspela izgradnja se upisuje u log, a posao i aplikacija nastavljaju da rade.

## Podešavanja

- `Neo4j`: `Uri`, `Username` i `Password`. Adresa i korisničko ime za lokalni rad su u `appsettings.Development.json`, a lozinka samo u user-secrets ili u promenljivoj `Neo4j__Password`. Postupak je u protokolu `docs/protocols/podesavanje-radne-stanice.md`.
- `Recommendations:GraphRefresh`: `Interval` (najduže vreme između dve izgradnje) i `Delay` (koliko se posle zahteva čeka na druge zahteve).

Kada su `Uri` ili `Password` prazni, graf nije podešen: aplikacija radi normalno, posao to jednom upiše u log i završi se, a kandidati su nedostupni. Isto važi za korisnika kada Neo4j ne odgovara: modul od njega odustaje za nekoliko sekundi. Koristi se samo ono što ima Neo4j Community, izdanje 5.23 ili novije, i njegova jedina baza `neo4j`.

## Odstupanje od strukture modula

Kao i Weather, modul ima jedan projekat umesto pet, poseban projekat za kontrakt i nema direktorijum `Api`, jer ga pozivaju samo drugi moduli.

- `Core` sadrži agregat `RecommendationPreferences` (jedan po korisniku), vrednosni objekat `SharedFollows` sa pravilom o skrivanju broja, vrednosni objekat `TourTransition` sa pravilom o najmanje 3 korisnika, port `IUserGraph` za čitanje grafa i port `IUserGraphWriter` za njegovu izgradnju, grupu `GraphBuilding` i klasu `RecommendationsApi`, koja implementira kontrakt i svako pitanje prosleđuje klasi koja na njega odgovara: `UserCandidateQueries` za kandidate, `UserConnectionQueries` za povezanost sa korisnikom, `TourCandidateQueries` za ture i `PreferencesService` za odbacivanje i isključivanje.
- `Infrastructure/Graph` sadrži adaptere `Neo4jUserGraph` i `Neo4jUserGraphWriter`, njihovu zajedničku vezu `Neo4jConnection` i posao `GraphRefreshJob`, a `Infrastructure/Persistence` `RecommendationsDbContext`, repozitorijum i migracije.

Migracije se dodaju komandom `dotnet ef migrations add <Ime> --project Modules/Recommendations/Recommendations --startup-project Host.Api --context RecommendationsDbContext --output-dir Infrastructure/Persistence/Migrations`.

## Testovi

Testovi grafa rade nad pravim Neo4j-em, a veze zadaju lažne klase `FakeSocialApi`, `FakeExplorationApi` i `FakePaymentApi`. Označeni su atributom `Neo4jFact`: bez podešene lozinke se preskaču, a sa njom se izvršavaju i padaju ako Neo4j ne radi. CI ih uvek izvršava. Ovi testovi brišu korisnike, klubove i ture iz lokalnog grafa; aplikacija ih vraća pri sledećem pokretanju. `ExplorerApiFactory` graf isključuje za sve druge module.
